namespace Match3.Mechanics.Runtime
{
    public readonly struct SwapOutcome
    {
        public readonly int ColorA;
        public readonly int MatchedA;
        public readonly int ColorB;
        public readonly int MatchedB;
        public readonly bool CreatesSpecial;

        public SwapOutcome(int colorA, int matchedA, int colorB, int matchedB, bool createsSpecial)
        {
            ColorA = colorA;
            MatchedA = matchedA;
            ColorB = colorB;
            MatchedB = matchedB;
            CreatesSpecial = createsSpecial;
        }

        public int Matched => MatchedA + MatchedB;
    }
}
