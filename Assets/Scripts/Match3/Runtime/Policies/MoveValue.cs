using Match3.Sessions.Runtime;

namespace Match3.Policies.Runtime
{
    public static class MoveValue
    {
        public const double WinBonus = 1.0;

        public static double Of(GameSession before, GameSession after)
        {
            var value = (double)after.GoalProgress - before.GoalProgress;
            if (after.Status == SessionStatus.Won)
            {
                value += WinBonus + (double)after.MovesLeft / after.Level.moveLimit;
            }

            return value;
        }
    }
}
