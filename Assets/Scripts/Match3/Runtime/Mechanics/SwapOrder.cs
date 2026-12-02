using Match3.Boards.Runtime;

namespace Match3.Mechanics.Runtime
{
    public static class SwapOrder
    {
        private const int RightDirection = 0;
        private const int UpDirection = 1;

        public static (int Direction, int Row, int Column) Of(Move move)
        {
            var normalized = move.Normalized();
            var direction = normalized.To.X > normalized.From.X ? RightDirection : UpDirection;
            return (direction, normalized.From.Y, normalized.From.X);
        }
    }
}
