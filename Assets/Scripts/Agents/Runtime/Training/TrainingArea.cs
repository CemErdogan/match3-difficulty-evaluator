using System.Collections.Generic;
using Agents.Learning.Runtime;
using Project.Settings.Runtime;
using Unity.MLAgents;
using UnityEngine;

namespace Agents.Training.Runtime
{
    public class TrainingArea : MonoBehaviour
    {
        private const string TrainerFinishedMessage = "Trainer disconnected; training scene finished.";

        [SerializeField] private Match3Agent agentPrefab;
        [SerializeField] private GameSettings settings;
        [SerializeField] private int agentCount = 64;
        [SerializeField] private float stepBudgetSeconds = 0.5f;

        private readonly List<Match3Agent> _agents = new();
        private bool _finished;

        private void Awake()
        {
            BatchRun.WatchForExceptions();
            if (BatchRun.IsActive && !Academy.Instance.IsCommunicatorOn)
            {
                _finished = true;
                BatchRun.Fail("No trainer connected; start mlagents-learn before the training scene.");
                return;
            }

            Academy.Instance.AutomaticSteppingEnabled = false;
            var baseSeed = (ulong)System.DateTime.UtcNow.Ticks ^ (ulong)System.Diagnostics.Process.GetCurrentProcess().Id;
            for (var i = 0; i < agentCount; i++)
            {
                var agent = Instantiate(agentPrefab, transform);
                agent.name = $"{agentPrefab.name}-{i:00}";
                agent.AutoRequestDecisions = false;
                agent.LevelProvider = new ProceduralLevelProvider(settings.Procedural, baseSeed + (ulong)i * 7919UL);
                agent.gameObject.SetActive(true);
                _agents.Add(agent);
            }
        }

        private void OnEnable()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.update += StepWithinBudget;
            if (BatchRun.IsActive)
            {
                UnityEditor.EditorApplication.playModeStateChanged += ExitWhenPlayModeEnds;
            }
#endif
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.update -= StepWithinBudget;
#endif
        }

        private void OnDestroy()
        {
            BatchRun.StopWatchingForExceptions();
        }

#if UNITY_EDITOR
        private static void ExitWhenPlayModeEnds(UnityEditor.PlayModeStateChange change)
        {
            if (change == UnityEditor.PlayModeStateChange.EnteredEditMode)
            {
                UnityEditor.EditorApplication.playModeStateChanged -= ExitWhenPlayModeEnds;
                BatchRun.Succeed(TrainerFinishedMessage);
            }
        }
#endif

#if !UNITY_EDITOR
        private void Update()
        {
            StepWithinBudget();
        }
#endif

        private void StepWithinBudget()
        {
            if (_finished)
            {
                return;
            }

            if (BatchRun.IsActive && !Academy.Instance.IsCommunicatorOn)
            {
                _finished = true;
                BatchRun.Succeed(TrainerFinishedMessage);
                return;
            }

            var start = Time.realtimeSinceStartup;
            do
            {
                foreach (var agent in _agents)
                {
                    agent.RequestMove();
                }

                Academy.Instance.EnvironmentStep();
            }
            while (Time.realtimeSinceStartup - start < stepBudgetSeconds);
        }
    }
}
