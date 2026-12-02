using System.Collections.Generic;
using Match3.Boards.Runtime;
using Match3.Randomness.Runtime;
using Match3.Sessions.Runtime;

namespace Match3.Policies.Runtime
{
    public sealed class LookaheadPolicy : IPolicy
    {
        private const ulong ContinuationStream = 0xA11CEUL;

        private readonly Pcg32 _random;
        private readonly int _samples;
        private readonly int _depth;
        private readonly ulong[] _sampleSeeds;

        public LookaheadPolicy(ulong seed, int samples, int depth)
        {
            _random = new Pcg32(seed);
            _samples = samples;
            _depth = depth;
            _sampleSeeds = new ulong[samples];
        }

        public string Name => PolicyNames.Lookahead;

        public Move Choose(GameSession session)
        {
            return Choose(session, session.ValidMoves);
        }

        public Move Choose(GameSession session, IReadOnlyList<Move> moves)
        {
            var best = moves[0];
            var bestValue = double.NegativeInfinity;
            var ties = 0;
            for (var sample = 0; sample < _samples; sample++)
            {
                _sampleSeeds[sample] = _random.NextULong();
            }

            foreach (var move in moves)
            {
                var total = 0.0;
                for (var sample = 0; sample < _samples; sample++)
                {
                    total += Rollout(session, move, _sampleSeeds[sample]);
                }

                var value = total / _samples;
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

        private double Rollout(GameSession session, Move first, ulong sampleSeed)
        {
            var clone = session.Clone(sampleSeed);
            var continuation = new Pcg32(sampleSeed, ContinuationStream);
            clone.Apply(first);
            for (var step = 1; step < _depth && clone.Status == SessionStatus.Playing; step++)
            {
                var moves = clone.ValidMoves;
                clone.Apply(moves[continuation.NextInt(moves.Count)]);
            }

            return MoveValue.Of(session, clone);
        }
    }
}
