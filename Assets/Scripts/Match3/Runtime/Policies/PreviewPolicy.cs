using System.Collections.Generic;
using Match3.Boards.Runtime;
using Match3.Mechanics.Runtime;
using Match3.Sessions.Runtime;

namespace Match3.Policies.Runtime
{
    public sealed class PreviewPolicy : IPolicy
    {
        public string Name => PolicyNames.Preview;

        public Move Choose(GameSession session)
        {
            return Choose(session, session.ValidMoves);
        }

        public Move Choose(GameSession session, IReadOnlyList<Move> moves)
        {
            var found = false;
            var best = moves[0];
            var bestValue = 0f;
            var bestOrder = (Direction: 0, Row: 0, Column: 0);
            foreach (var move in moves)
            {
                if (move.IsTap)
                {
                    continue;
                }

                var outcome = SwapPreview.Evaluate(session.Board, move);
                var value = outcome.Matched == 0 ? 0f : PreviewValue.Of(session, outcome);
                var order = SwapOrder.Of(move);
                if (!found || value > bestValue || (value == bestValue && order.CompareTo(bestOrder) < 0))
                {
                    found = true;
                    best = move;
                    bestValue = value;
                    bestOrder = order;
                }
            }

            return best;
        }
    }
}
