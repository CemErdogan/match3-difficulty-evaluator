using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Agents.Learning.Runtime;
using Agents.Training.Runtime;
using Match3.Episodes.Runtime;
using Match3.Levels.Runtime;
using Match3.Sessions.Runtime;
using Project.Levels.Runtime;
using Project.Settings.Runtime;
using Unity.MLAgents;
using UnityEngine;

namespace Evaluation.Runtime
{
    public class EvaluationRunner : MonoBehaviour
    {
        private const string EpisodesArgument = "-episodes";
        private const string OutputArgument = "-out";
        private const string ValidationArgument = "-validation";

        [SerializeField] private Match3Agent agentPrefab;
        [SerializeField] private LevelCatalog levels;
        [SerializeField] private AgentTierCatalog tiers;
        [SerializeField] private int episodesPerLevel = 500;
        [SerializeField] private int agentsPerLevel = 25;
        [SerializeField] private string outputPath = "results/episodes/ppo.csv";
        [SerializeField] private float stepBudgetSeconds = 0.5f;
        [SerializeField] private bool useValidationLevels;
        [SerializeField] private int validationLevelCount = 60;
        [SerializeField] private int validationSeed = 2026;
        [SerializeField] private GameSettings settings;

        private readonly List<EpisodeRecord> _records = new();
        private readonly List<Match3Agent> _active = new();
        private readonly Dictionary<Match3Agent, int> _remaining = new();
        private IReadOnlyList<LevelData> _levels;
        private int _tierIndex = -1;
        private float _tierStarted;

        public event Action<string> Finished;

        public bool IsRunning { get; private set; }

        private void Awake()
        {
            ReadArguments();
            _levels = useValidationLevels ? ValidationLevels.Generate(settings.Procedural, validationSeed, validationLevelCount) : levels.Levels;
            Academy.Instance.AutomaticSteppingEnabled = false;
            IsRunning = true;
            StartNextTier();
        }

        private void OnEnable()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.update += Step;
#endif
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.update -= Step;
#endif
        }

#if !UNITY_EDITOR
        private void Update()
        {
            Step();
        }
#endif

        private void Step()
        {
            if (!IsRunning)
            {
                return;
            }

            var start = Time.realtimeSinceStartup;
            do
            {
                if (_remaining.Values.All(count => count <= 0))
                {
                    FinishTier();
                    return;
                }

                foreach (var agent in _active)
                {
                    agent.RequestMove();
                }

                Academy.Instance.EnvironmentStep();
            }
            while (Time.realtimeSinceStartup - start < stepBudgetSeconds);
        }

        private void StartNextTier()
        {
            _tierIndex++;
            if (_tierIndex >= tiers.Tiers.Count)
            {
                Complete();
                return;
            }

            var tier = tiers.Tiers[_tierIndex];
            var perAgent = Mathf.CeilToInt((float)episodesPerLevel / agentsPerLevel);
            foreach (var level in _levels)
            {
                for (var slot = 0; slot < agentsPerLevel; slot++)
                {
                    var first = slot * perAgent;
                    var count = Mathf.Min(perAgent, episodesPerLevel - first);
                    if (count <= 0)
                    {
                        break;
                    }

                    SpawnAgent(tier, level, first, count);
                }
            }

            _tierStarted = Time.realtimeSinceStartup;
            Debug.Log($"Evaluating {tier.name} with {_active.Count} agents");
        }

        private void SpawnAgent(AgentTier tier, LevelData level, int firstEpisode, int count)
        {
            var agent = Instantiate(agentPrefab, transform);
            agent.name = $"{tier.name}-{level.id}-{firstEpisode}";
            agent.AutoRequestDecisions = false;
            agent.LevelProvider = new FixedLevelProvider(level, firstEpisode);
            InferenceSetup.UseModel(agent, tier);
            _remaining[agent] = count;
            agent.SessionEnded += (session, episode) => OnSessionEnded(agent, tier, session, episode);
            agent.gameObject.SetActive(true);
            _active.Add(agent);
        }

        private void OnSessionEnded(Match3Agent agent, AgentTier tier, GameSession session, int episode)
        {
            if (_remaining[agent] <= 0)
            {
                return;
            }

            _records.Add(EpisodeRunner.ToRecord(session, tier.name, episode));
            _remaining[agent]--;
            if (_remaining[agent] == 0)
            {
                agent.LevelProvider = null;
            }
        }

        private void FinishTier()
        {
            Debug.Log($"{tiers.Tiers[_tierIndex].name} done in {Time.realtimeSinceStartup - _tierStarted:0.0}s");
            foreach (var agent in _active)
            {
                Destroy(agent.gameObject);
            }

            _active.Clear();
            _remaining.Clear();
            StartNextTier();
        }

        private void Complete()
        {
            IsRunning = false;
            var ordered = _records.OrderBy(r => r.LevelId).ThenBy(r => r.Policy).ThenBy(r => r.Episode);
            var directory = Path.GetDirectoryName(Path.GetFullPath(outputPath));
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllLines(outputPath, new[] { EpisodeCsv.Header }.Concat(ordered.Select(EpisodeCsv.Format)));
            Finished?.Invoke(outputPath);
            BatchRun.Succeed($"Wrote {_records.Count} episodes to {outputPath}");
        }

        private void ReadArguments()
        {
            episodesPerLevel = BatchRun.Argument(EpisodesArgument, episodesPerLevel);
            outputPath = BatchRun.Argument(OutputArgument, outputPath);
            if (BatchRun.HasArgument(ValidationArgument))
            {
                useValidationLevels = true;
                validationLevelCount = BatchRun.Argument(ValidationArgument, validationLevelCount);
            }
        }
    }
}
