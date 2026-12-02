using Unity.MLAgents.Sensors;
using UnityEngine;

namespace Agents.Boards.Runtime
{
    public class BoardSensorComponent : SensorComponent
    {
        private const string SensorName = "Board";

        [SerializeField] private SessionBoard board;

        public override ISensor[] CreateSensors()
        {
            return new ISensor[] { new BoardSensor(board, SensorName) };
        }
    }
}
