using System.Collections.Generic;
using Match3.Boards.Runtime;
using Match3.Randomness.Runtime;
using Match3.Sessions.Runtime;

namespace Match3.Policies.Runtime
{
    public sealed class RandomPolicy : IPolicy
    {
        private readonly Pcg32 _random;

        public RandomPolicy(ulong seed)
        {
            _random = new Pcg32(seed);
        }

        public string Name => PolicyNames.Random;

        public Move Choose(GameSession session)
        {
            return Choose(session, session.ValidMoves);
        }

        public Move Choose(GameSession session, IReadOnlyList<Move> moves)
        {
            return moves[_random.NextInt(moves.Count)];
        }
    }
}
