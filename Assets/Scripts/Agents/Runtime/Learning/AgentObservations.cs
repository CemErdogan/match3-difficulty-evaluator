using Match3.Levels.Runtime;
using Match3.Sessions.Runtime;
using Unity.MLAgents.Sensors;

namespace Agents.Learning.Runtime
{
    public static class AgentObservations
    {
        public const string BehaviorName = "Match3";
        public const int Size = 4 + 2 * LevelLimits.MaxColors;
        public const float MoveScale = 40f;

        public static void Write(VectorSensor sensor, GameSession session)
        {
            var level = session.Level;
            sensor.AddObservation((float)session.MovesLeft / level.moveLimit);
            sensor.AddObservation(session.MovesLeft / MoveScale);
            sensor.AddObservation(level.goalType == GoalType.Score ? 1f : 0f);
            sensor.AddObservation(1f - session.GoalProgress);

            for (var color = 0; color < LevelLimits.MaxColors; color++)
            {
                var target = TargetFor(level, color);
                var isTarget = target != null;
                var remaining = isTarget ? 1f - System.Math.Min(1f, (float)session.Collected[color] / target.count) : 0f;
                sensor.AddObservation(isTarget ? 1f : 0f);
                sensor.AddObservation(remaining);
            }
        }

        private static CollectTarget TargetFor(LevelData level, int color)
        {
            if (level.goalType != GoalType.Collect)
            {
                return null;
            }

            foreach (var target in level.collectTargets)
            {
                if (target.color == color)
                {
                    return target;
                }
            }

            return null;
        }
    }
}
