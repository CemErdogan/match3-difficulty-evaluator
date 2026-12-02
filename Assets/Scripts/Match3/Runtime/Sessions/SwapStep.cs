using Match3.Boards.Runtime;

namespace Match3.Sessions.Runtime
{
    public sealed class SwapStep : ResolutionStep
    {
        public SwapStep(Move move)
        {
            Move = move;
        }

        public Move Move { get; }
    }
}
