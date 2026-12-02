using Match3.Policies.Runtime;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Integrations.Match3;
using UnityEngine;

namespace Agents.Boards.Runtime
{
    public class SessionActuatorComponent : ActuatorComponent
    {
        private const string ActuatorName = "Board";

        [SerializeField] private SessionBoard board;

        private SessionActuator _actuator;
        private IPolicy _teacher;

        public IPolicy Teacher
        {
            get => _teacher;
            set
            {
                _teacher = value;
                if (_actuator != null)
                {
                    _actuator.Teacher = value;
                }
            }
        }

        public override ActionSpec ActionSpec => ActionSpec.MakeDiscrete(Move.NumPotentialMoves(SessionBoard.MaxSize));

        public override IActuator[] CreateActuators()
        {
            _actuator = new SessionActuator(board, ActuatorName) { Teacher = _teacher };
            return new IActuator[] { _actuator };
        }
    }
}
