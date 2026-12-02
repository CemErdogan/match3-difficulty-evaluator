using Match3.Levels.Runtime;
using Match3.Sessions.Runtime;

namespace Match3.Mechanics.Runtime
{
    public static class PreviewValue
    {
        public const float PreviewScale = 6f;
        public const float OffGoalWeight = 0.2f;

        public static float Of(GameSession session, SwapOutcome outcome)
        {
            var value = outcome.MatchedA * GoalWeight(session, outcome.ColorA) + outcome.MatchedB * GoalWeight(session, outcome.ColorB);
            return System.Math.Min(1f, value / PreviewScale);
        }

        public static float GoalWeight(GameSession session, int color)
        {
            var level = session.Level;
            if (level.goalType == GoalType.Score || color < 0)
            {
                return 1f;
            }

            foreach (var target in level.collectTargets)
            {
                if (target.color == color && session.Collected[color] < target.count)
                {
                    return 1f;
                }
            }

            return OffGoalWeight;
        }
    }
}
