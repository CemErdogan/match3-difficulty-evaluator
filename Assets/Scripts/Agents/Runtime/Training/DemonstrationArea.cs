using System;
using System.Collections.Generic;
using Agents.Boards.Runtime;
using Agents.Learning.Runtime;
using Match3.Policies.Runtime;
using Project.Settings.Runtime;
using Unity.MLAgents;
using Unity.MLAgents.Demonstrations;
using Unity.MLAgents.Policies;
using UnityEngine;

namespace Agents.Training.Runtime
{
    public class DemonstrationArea : MonoBehaviour
    {
        private const string TeacherArgument = "-demoTeacher";
        private const string DirectoryArgument = "-demoDirectory";
        private const string NameArgument = "-demoName";
        private const string StepsArgument = "-demoStepsPerAgent";
        private const string AgentsArgument = "-demoAgents";
        private const string SeedArgument = "-demoSeed";
        private const int AgentSeedStride = 104729;

        [SerializeField] private Match3Agent agentPrefab;
        [SerializeField] private GameSettings settings;
        [SerializeField] private int agentCount = 64;
        [SerializeField] private int stepsPerAgent = 2400;
        [SerializeField] private string teacher = PolicyNames.Lookahead;
        [SerializeField] private string demonstrationName = "lookahead";
        [SerializeField] private string directory = "training/demos";
        [SerializeField] private int seed = 4242;
        [SerializeField] private float stepBudgetSeconds = 0.5f;

        private readonly List<(Match3Agent agent, DemonstrationRecorder recorder)> _agents = new();
        private int _steps;
        private bool _closed;
        private float _recordingStarted = -1f;

        private void Awake()
        {
            BatchRun.WatchForExceptions();
            ReadArguments();
            Academy.Instance.AutomaticSteppingEnabled = false;
            for (var i = 0; i < agentCount; i++)
            {
                var agent = Instantiate(agentPrefab, transform);
                agent.name = $"{agentPrefab.name}-teacher-{i:00}";
                agent.AutoRequestDecisions = false;
                var agentSeed = (ulong)(seed + i * AgentSeedStride);
                agent.LevelProvider = new ProceduralLevelProvider(settings.Procedural, agentSeed);
                agent.GetComponent<BehaviorParameters>().BehaviorType = BehaviorType.HeuristicOnly;
                agent.GetComponent<SessionActuatorComponent>().Teacher = HeuristicPolicies.Create(teacher, agentSeed);
                var recorder = agent.GetComponent<DemonstrationRecorder>();
                recorder.Record = true;
                recorder.DemonstrationName = demonstrationName;
                recorder.DemonstrationDirectory = directory;
                agent.gameObject.SetActive(true);
                _agents.Add((agent, recorder));
            }

            Debug.Log($"Recording {stepsPerAgent} steps for each of {agentCount} {teacher} teachers as '{demonstrationName}' to {directory}");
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
            CloseAll();
        }

        private void OnDestroy()
        {
            BatchRun.StopWatchingForExceptions();
        }

#if !UNITY_EDITOR
        private void Update()
        {
            Step();
        }
#endif

        private void Step()
        {
            if (_closed)
            {
                return;
            }

            if (_recordingStarted < 0f)
            {
                _recordingStarted = Time.realtimeSinceStartup;
            }

            var start = Time.realtimeSinceStartup;
            while (_steps < stepsPerAgent && Time.realtimeSinceStartup - start < stepBudgetSeconds)
            {
                foreach (var (agent, _) in _agents)
                {
                    agent.RequestMove();
                }

                Academy.Instance.EnvironmentStep();
                _steps++;
            }

            if (_steps >= stepsPerAgent)
            {
                CloseAll();
                var total = _steps * _agents.Count;
                var seconds = Mathf.Max(Time.realtimeSinceStartup - _recordingStarted, float.Epsilon);
                BatchRun.Succeed($"Recorded {total} demonstration steps to {directory} in {seconds:0.0}s ({total / seconds:0} steps/s)");
            }
        }

        private void CloseAll()
        {
            if (_closed)
            {
                return;
            }

            _closed = true;
            foreach (var (_, recorder) in _agents)
            {
                recorder.Record = false;
                recorder.Close();
            }
        }

        private void ReadArguments()
        {
            teacher = BatchRun.Argument(TeacherArgument, teacher);
            directory = BatchRun.Argument(DirectoryArgument, directory);
            demonstrationName = BatchRun.Argument(NameArgument, demonstrationName);
            stepsPerAgent = BatchRun.Argument(StepsArgument, stepsPerAgent);
            agentCount = BatchRun.Argument(AgentsArgument, agentCount);
            seed = BatchRun.Argument(SeedArgument, seed);
        }
    }
}
