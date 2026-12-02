using Match3.Randomness.Runtime;

namespace Match3.Episodes.Runtime
{
    public static class SeedSchedule
    {
        private const ulong FnvOffset = 14695981039346656037UL;
        private const ulong FnvPrime = 1099511628211UL;
        private const ulong PolicySalt = 0x9E3779B97F4A7C15UL;

        public static ulong BoardSeed(string levelId, int episode)
        {
            return SplitMix64.Mix(Hash(levelId) ^ (ulong)episode);
        }

        public static ulong PolicySeed(string policyName, ulong boardSeed)
        {
            return SplitMix64.Mix(Hash(policyName) ^ boardSeed ^ PolicySalt);
        }

        public static ulong Hash(string text)
        {
            var hash = FnvOffset;
            foreach (var character in text)
            {
                hash = unchecked((hash ^ character) * FnvPrime);
            }

            return hash;
        }
    }
}
