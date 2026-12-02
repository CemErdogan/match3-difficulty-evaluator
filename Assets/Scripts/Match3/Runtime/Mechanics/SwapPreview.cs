using Match3.Boards.Runtime;
using Match3.Items.Runtime;

namespace Match3.Mechanics.Runtime
{
    public static class SwapPreview
    {
        public static SwapOutcome Evaluate(Board board, Move move)
        {
            if (!MoveFinder.IsValid(board, move))
            {
                return default;
            }

            board.Swap(move.From, move.To);
            var (matchedA, specialA) = RunsThrough(board, move.To);
            var (matchedB, specialB) = RunsThrough(board, move.From);
            var outcome = new SwapOutcome(board.ColorAt(move.To.X, move.To.Y), matchedA, board.ColorAt(move.From.X, move.From.Y), matchedB, specialA || specialB);
            board.Swap(move.From, move.To);
            return outcome;
        }

        private static (int matched, bool special) RunsThrough(Board board, CellPosition cell)
        {
            var color = board.ColorAt(cell.X, cell.Y);
            if (color == Item.NoColor)
            {
                return (0, false);
            }

            var horizontal = 1 + MatchFinder.Count(board, cell, color, -1, 0) + MatchFinder.Count(board, cell, color, 1, 0);
            var vertical = 1 + MatchFinder.Count(board, cell, color, 0, -1) + MatchFinder.Count(board, cell, color, 0, 1);
            var hasHorizontal = horizontal >= MatchRules.MinRunLength;
            var hasVertical = vertical >= MatchRules.MinRunLength;
            var matched = (hasHorizontal ? horizontal : 0) + (hasVertical ? vertical : 0) - (hasHorizontal && hasVertical ? 1 : 0);
            var special = (hasHorizontal && hasVertical) || horizontal >= MatchRules.RocketRunLength || vertical >= MatchRules.RocketRunLength;
            return (matched, special);
        }
    }
}
