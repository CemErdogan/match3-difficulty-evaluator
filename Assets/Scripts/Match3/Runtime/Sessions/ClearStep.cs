using System.Collections.Generic;

namespace Match3.Sessions.Runtime
{
    public sealed class ClearStep : ResolutionStep
    {
        public ClearStep(int cascade, IReadOnlyList<ClearedItem> cleared, IReadOnlyList<ClearedItem> created, int scoreAfter)
        {
            Cascade = cascade;
            Cleared = cleared;
            Created = created;
            ScoreAfter = scoreAfter;
        }

        public int Cascade { get; }
        public IReadOnlyList<ClearedItem> Cleared { get; }
        public IReadOnlyList<ClearedItem> Created { get; }
        public int ScoreAfter { get; }
    }
}
