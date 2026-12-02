using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Match3.Episodes.Runtime;
using Match3.Levels.Runtime;
using Match3.Policies.Runtime;
using Match3.Mechanics.Runtime;

namespace Evaluation.Estimates.Editor
{
    public static class HeuristicEstimator
    {
        public static List<PolicyEstimate> Run(LevelData level, ScoringRules scoring, int episodes, CancellationToken cancel, System.Action<float> progress)
        {
            var results = new List<PolicyEstimate>();
            var total = HeuristicPolicies.All.Length * episodes;
            var done = 0;
            foreach (var name in HeuristicPolicies.All)
            {
                var records = new EpisodeRecord[episodes];
                Parallel.For(0, episodes, new ParallelOptions { CancellationToken = cancel }, episode =>
                {
                    var policy = HeuristicPolicies.Create(name, SeedSchedule.BoardSeed(level.id, episode));
                    records[episode] = EpisodeRunner.Run(level, scoring, policy, episode);
                    progress((float)Interlocked.Increment(ref done) / total);
                });

                var wins = records.Count(r => r.Won);
                var (low, high) = WilsonInterval.Of(wins, episodes);
                results.Add(new PolicyEstimate
                {
                    Policy = name,
                    Episodes = episodes,
                    Wins = wins,
                    Low = low,
                    High = high,
                    MeanMovesLeftOnWin = wins == 0 ? 0.0 : records.Where(r => r.Won).Average(r => r.MovesLeft)
                });
            }

            return results;
        }
    }
}
