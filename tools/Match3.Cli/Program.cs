using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Match3.Episodes.Runtime;
using Match3.Levels.Runtime;
using Match3.Policies.Runtime;
using Match3.Mechanics.Runtime;

namespace Match3.Cli
{
    public static class Program
    {
        private const int DefaultSkillSteps = 10;
        private const int DefaultEpisodes = 200;
        private const int DefaultProceduralSeed = 1;
        private const int DefaultProceduralCount = 200;
        private const int ProbeSize = 8;
        private const int ProbeColors = 5;
        private const int ProbeMoves = 20;
        private const int ProbeTargetScore = 5000;
        private const int ProbeCollectCount = 30;
        private const int WinRateBuckets = 5;
        private const string ProbeId = "probe";
        private const string CollectGoal = "collect";
        private const string ScoreGoal = "score";
        private const string PolicySummary = "policies";
        private const string LevelSummary = "levels";

        private const string Usage =
            "usage:\n" +
            "  evaluate   --levels <dir> [--only id,id] [--episodes N] [--policies a,b] [--out file.csv] [--summary levels|policies]\n" +
            "  skill-curve --levels <dir> [--only id,id] [--episodes N] [--steps K] [--out file.csv]\n" +
            "  procedural [--seed S] [--count N] [--episodes N] [--policies a,b] [--out file.csv] [--summary levels|policies]\n" +
            "  probe      [--width W] [--height H] [--colors C] [--moves M] [--goal score|collect] [--target T] [--collect N] [--episodes N]";

        private static readonly HashSet<string> KnownOptions = new()
        {
            "levels", "only", "episodes", "policies", "out", "summary", "seed", "count",
            "width", "height", "colors", "moves", "goal", "target", "collect", "steps"
        };

        public static int Main(string[] args)
        {
            var options = Options.Parse(args);
            var unknown = options.Keys.Where(key => !KnownOptions.Contains(key)).ToList();
            if (unknown.Count > 0)
            {
                Console.Error.WriteLine($"unknown option(s): --{string.Join(", --", unknown)}");
                Console.Error.WriteLine(Usage);
                return 1;
            }

            if (options.Command == "evaluate")
            {
                Evaluate(LoadLevels(options), options, HeuristicAgents(options));
                return 0;
            }

            if (options.Command == "skill-curve")
            {
                Evaluate(LoadLevels(options), options, SkillAgents(options.GetInt("steps", DefaultSkillSteps)));
                return 0;
            }

            if (options.Command == "probe")
            {
                var level = new LevelData
                {
                    id = ProbeId,
                    width = options.GetInt("width", ProbeSize),
                    height = options.GetInt("height", ProbeSize),
                    colorCount = options.GetInt("colors", ProbeColors),
                    moveLimit = options.GetInt("moves", ProbeMoves),
                    goalType = options.Get("goal", ScoreGoal) == CollectGoal ? GoalType.Collect : GoalType.Score,
                    targetScore = options.GetInt("target", ProbeTargetScore),
                    collectTargets = new[] { new CollectTarget(0, options.GetInt("collect", ProbeCollectCount)) }
                };
                Evaluate(new List<LevelData> { level }, options, HeuristicAgents(options));
                return 0;
            }

            if (options.Command == "procedural")
            {
                var generated = ValidationLevels.Generate(new ProceduralLevelSettings(), options.GetInt("seed", DefaultProceduralSeed), options.GetInt("count", DefaultProceduralCount));
                Evaluate(generated, options, HeuristicAgents(options));
                return 0;
            }

            Console.Error.WriteLine(Usage);
            return 1;
        }

        private static List<LevelData> LoadLevels(Options options)
        {
            var levels = LevelFiles.Load(options.Get("levels", "Assets/Levels"));
            var only = options.Get("only", "");
            if (only.Length == 0)
            {
                return levels;
            }

            var ids = new HashSet<string>(only.Split(','));
            return levels.Where(level => ids.Contains(level.id)).ToList();
        }

        private static List<Func<ulong, IPolicy>> HeuristicAgents(Options options)
        {
            return options.Get("policies", string.Join(",", HeuristicPolicies.All)).Split(',')
                .Select(name => (Func<ulong, IPolicy>)(seed => HeuristicPolicies.Create(name, seed)))
                .ToList();
        }

        private static List<Func<ulong, IPolicy>> SkillAgents(int steps)
        {
            return Enumerable.Range(0, steps + 1)
                .Select(step => (double)step / steps)
                .Select(skill => (Func<ulong, IPolicy>)(seed => new SkillPolicy(skill, seed)))
                .ToList();
        }

        private static void Evaluate(List<LevelData> levels, Options options, List<Func<ulong, IPolicy>> agents)
        {
            var episodes = options.GetInt("episodes", DefaultEpisodes);
            var scoring = new ScoringRules();
            var jobs = new List<(LevelData level, Func<ulong, IPolicy> agent, int episode)>();
            foreach (var level in levels)
            {
                foreach (var agent in agents)
                {
                    for (var episode = 0; episode < episodes; episode++)
                    {
                        jobs.Add((level, agent, episode));
                    }
                }
            }

            var records = new ConcurrentBag<EpisodeRecord>();
            var watch = Stopwatch.StartNew();
            Parallel.ForEach(jobs, job =>
            {
                var policy = job.agent(SeedSchedule.BoardSeed(job.level.id, job.episode));
                records.Add(EpisodeRunner.Run(job.level, scoring, policy, job.episode));
            });

            var ordered = records.OrderBy(r => r.LevelId).ThenBy(r => r.Policy).ThenBy(r => r.Episode).ToList();
            var output = options.Get("out", "");
            if (output.Length > 0)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
                File.WriteAllLines(output, new[] { EpisodeCsv.Header }.Concat(ordered.Select(EpisodeCsv.Format)));
            }

            if (options.Get("summary", LevelSummary) == PolicySummary)
            {
                foreach (var group in ordered.GroupBy(r => r.Policy))
                {
                    var perLevel = group.GroupBy(r => r.LevelId).Select(g => g.Average(r => r.Won ? 1.0 : 0.0)).ToList();
                    var buckets = new int[WinRateBuckets];
                    foreach (var rate in perLevel)
                    {
                        buckets[Math.Min(WinRateBuckets - 1, (int)(rate * WinRateBuckets))]++;
                    }

                    Console.WriteLine($"{group.Key,-10} mean win {100.0 * perLevel.Average(),5:0.0}%  level win-rate histogram [0-20,20-40,40-60,60-80,80-100]: {string.Join(" ", buckets)}");
                }

                Console.WriteLine($"{jobs.Count} episodes in {watch.Elapsed.TotalSeconds:0.0}s");
                return;
            }

            foreach (var group in ordered.GroupBy(r => (r.LevelId, r.Policy)))
            {
                var wins = group.Count(r => r.Won);
                var total = group.Count();
                var meanScore = group.Average(r => r.FinalScore);
                var meanLeft = group.Where(r => r.Won).Select(r => (double)r.MovesLeft).DefaultIfEmpty(0).Average();
                Console.WriteLine($"{group.Key.LevelId,-22} {group.Key.Policy,-10} win {100.0 * wins / total,5:0.0}%  score {meanScore,8:0}  movesLeftOnWin {meanLeft,5:0.0}");
            }

            Console.WriteLine($"{jobs.Count} episodes in {watch.Elapsed.TotalSeconds:0.0}s");
        }
    }
}
