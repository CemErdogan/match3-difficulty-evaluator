using System.Collections.Generic;
using Match3.Mechanics.Runtime;

namespace Match3.Sessions.Runtime
{
    public sealed class GravityStep : ResolutionStep
    {
        public GravityStep(IReadOnlyList<ItemFall> falls, IReadOnlyList<ItemSpawn> spawns)
        {
            Falls = falls;
            Spawns = spawns;
        }

        public IReadOnlyList<ItemFall> Falls { get; }
        public IReadOnlyList<ItemSpawn> Spawns { get; }
    }
}
