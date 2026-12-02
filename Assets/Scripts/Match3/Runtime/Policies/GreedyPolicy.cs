using System.Collections.Generic;
using Match3.Boards.Runtime;
using Match3.Randomness.Runtime;
using Match3.Sessions.Runtime;

namespace Match3.Policies.Runtime
{
    public sealed class GreedyPolicy : IPolicy
    {
        private readonly Pcg32 _random;

        public GreedyPolicy(ulong seed)
        {
            _random = new Pcg32(seed);
        }

        public string Name => PolicyNames.Greedy;

        public Move Choose(GameSession session)
        {
            return Choose(session, session.ValidMoves);
        }

        public Move Choose(GameSession session, IReadOnlyList<Move> moves)
        {
            var best = moves[0];
            var bestValue = double.NegativeInfinity;
            var ties = 0;
            var refillSeed = _random.NextULong();
            foreach (var move in moves)
            {
                var clone = session.Clone(refillSeed);
                clone.Apply(move);
                var value = MoveValue.Of(session, clone);
                if (value > bestValue)
                {
                    best = move;
                    bestValue = value;
                    ties = 1;
                }
                else if (value == bestValue)
                {
                    ties++;
                    if (_random.NextInt(ties) == 0)
                    {
                        best = move;
                    }
                }
            }

            return best;
        }
    }
}
