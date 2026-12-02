using System;
using Agents.Boards.Runtime;
using Match3.Sessions.Runtime;
using Unity.MLAgents.Integrations.Match3;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Agents.Tests
{
    public sealed class SessionBoardHarness : IDisposable
    {
        private const string HarnessName = "SessionBoardHarness";

        private readonly GameObject _gameObject;

        public SessionBoardHarness(GameSession session)
        {
            _gameObject = new GameObject(HarnessName);
            Board = _gameObject.AddComponent<SessionBoard>();
            Board.Session = session;
            Actuator = new SessionActuator(Board, HarnessName);
            Sensor = new BoardSensor(Board, HarnessName);
        }

        public SessionBoard Board { get; }
        public SessionActuator Actuator { get; }
        public BoardSensor Sensor { get; }
        public GameSession Session => Board.Session;

        public RecordingActionMask WriteMask()
        {
            var mask = new RecordingActionMask(Move.NumPotentialMoves(SessionBoard.MaxSize));
            Actuator.WriteDiscreteActionMask(mask);
            return mask;
        }

        public void Dispose()
        {
            Object.DestroyImmediate(_gameObject);
        }
    }
}
