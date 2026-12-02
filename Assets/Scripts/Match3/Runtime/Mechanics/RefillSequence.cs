using System;
using Match3.Randomness.Runtime;

namespace Match3.Mechanics.Runtime
{
    public sealed class RefillSequence
    {
        private const ulong RefillSalt = 0x5DEECE66DUL;
        private const int ColumnShift = 32;
        private const int HighBits = 32;

        private readonly ulong _seed;
        private readonly int[] _drawn;

        public RefillSequence(ulong sessionSeed, int columns)
        {
            _seed = SplitMix64.Mix(sessionSeed ^ RefillSalt);
            _drawn = new int[columns];
        }

        private RefillSequence(RefillSequence source, ulong sessionSeed)
        {
            _seed = SplitMix64.Mix(sessionSeed ^ RefillSalt);
            _drawn = (int[])source._drawn.Clone();
        }

        public int Drawn(int column)
        {
            return _drawn[column];
        }

        public uint Next(int column)
        {
            var index = (ulong)(uint)_drawn[column]++;
            return (uint)(SplitMix64.Mix(_seed ^ ((ulong)(uint)column << ColumnShift) ^ index) >> HighBits);
        }

        public RefillSequence Clone(ulong sessionSeed)
        {
            return new RefillSequence(this, sessionSeed);
        }

        public static int Scale(uint value, int exclusiveMax)
        {
            if (exclusiveMax <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(exclusiveMax));
            }

            return (int)(((ulong)value * (ulong)exclusiveMax) >> HighBits);
        }
    }
}
