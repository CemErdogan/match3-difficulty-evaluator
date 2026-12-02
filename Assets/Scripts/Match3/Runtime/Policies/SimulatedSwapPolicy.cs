using System.Collections.Generic;
using Match3.Boards.Runtime;
using Match3.Mechanics.Runtime;
using Match3.Sessions.Runtime;

namespace Match3.Policies.Runtime
{
    public sealed class SimulatedSwapPolicy : IPolicy
    {
        public string Name => PolicyNames.SimulatedSwap;

        public Move Choose(GameSession session)
        {
            return Choose(session, session.ValidMoves);
        }

        public Move Choose(GameSession session, IReadOnlyList<Move> moves)
        {
            var values = new SimulatedSwapValues(session);
            var found = false;
            var best = moves[0];
            var bestByte = 0;
            var bestOrder = (Direction: 0, Row: 0, Column: 0);
            foreach (var move in moves)
            {
                if (!values.Contains(move))
                {
                    continue;
                }

                var value = values.ByteOf(move);
                var order = SwapOrder.Of(move);
                if (!found || value > bestByte || (value == bestByte && order.CompareTo(bestOrder) < 0))
                {
                    found = true;
                    best = move;
                    bestByte = value;
                    bestOrder = order;
                }
            }

            return best;
        }
    }
}
