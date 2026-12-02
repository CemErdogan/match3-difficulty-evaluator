using Match3.Boards.Runtime;

namespace Match3.Sessions.Runtime
{
    public sealed class ShuffleStep : ResolutionStep
    {
        public ShuffleStep(Board boardAfter)
        {
            BoardAfter = boardAfter;
        }

        public Board BoardAfter { get; }
    }
}
