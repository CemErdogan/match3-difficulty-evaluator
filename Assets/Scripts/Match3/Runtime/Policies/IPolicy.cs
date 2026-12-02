using System.Collections.Generic;
using Match3.Boards.Runtime;
using Match3.Sessions.Runtime;

namespace Match3.Policies.Runtime
{
    public interface IPolicy
    {
        string Name { get; }
        Move Choose(GameSession session);
        Move Choose(GameSession session, IReadOnlyList<Move> moves);
    }
}
