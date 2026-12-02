using System;
using Agents.Boards.Runtime;
using Match3.Sessions.Runtime;
using Project.Settings.Runtime;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using UnityEngine;

namespace Agents.Learning.Runtime
{
    public class Match3Agent : Agent
    {
        [SerializeField] private SessionBoard board;
        [SerializeField] private GameSettings settings;

        private float _lastProgress;
        private int _episode;

        public event Action<GameSession> SessionStarted;
        public event Action<GameSession, MoveResolution> MoveResolved;
        public event Action<GameSession, int> SessionEnded;

        public ILevelProvider LevelProvider { get; set; }
        public bool RecordSteps { get; set; }
        public bool AutoRequestDecisions { get; set; } = true;
        public GameSession Session => board.Session;

        public override void Initialize()
        {
            board.MoveMade += OnMoveMade;
        }

        public override void OnEpisodeBegin()
        {
            if (LevelProvider == null)
            {
                board.Session = null;
                return;
            }

            var (level, seed, episode) = LevelProvider.Next();
            _episode = episode;
            _lastProgress = 0f;
            board.Session = new GameSession(level, settings.Scoring, seed, RecordSteps);
            SessionStarted?.Invoke(board.Session);
        }

        public override void CollectObservations(VectorSensor sensor)
        {
            if (Session == null)
            {
                for (var i = 0; i < AgentObservations.Size; i++)
                {
                    sensor.AddObservation(0f);
                }

                return;
            }

            AgentObservations.Write(sensor, Session);
        }

        public void RequestMove()
        {
            if (Session != null && Session.Status == SessionStatus.Playing)
            {
                RequestDecision();
            }
        }

        private void FixedUpdate()
        {
            if (AutoRequestDecisions)
            {
                RequestMove();
            }
        }

        private void OnMoveMade(MoveResolution resolution)
        {
            var session = Session;
            var rewards = settings.Rewards;
            var progress = session.GoalProgress;
            AddReward((progress - _lastProgress) * rewards.progressWeight);
            _lastProgress = progress;
            if (session.Status == SessionStatus.Won)
            {
                AddReward(rewards.winReward + rewards.movesLeftBonus * session.MovesLeft / session.Level.moveLimit);
            }

            MoveResolved?.Invoke(session, resolution);
            if (session.Status != SessionStatus.Playing)
            {
                SessionEnded?.Invoke(session, _episode);
                EndEpisode();
            }
        }
    }
}
