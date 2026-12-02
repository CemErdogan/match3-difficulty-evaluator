using Match3.Levels.Runtime;

namespace Match3.Mechanics.Runtime
{
    public sealed class SpawnTable
    {
        private readonly int[] _cumulative;

        private SpawnTable(int colorCount, int[] weights)
        {
            ColorCount = colorCount;
            if (weights == null || weights.Length == 0)
            {
                return;
            }

            _cumulative = new int[weights.Length];
            var total = 0;
            for (var color = 0; color < weights.Length; color++)
            {
                total += weights[color];
                _cumulative[color] = total;
            }
        }

        public int ColorCount { get; }
        public bool IsUniform => _cumulative == null;

        public static SpawnTable Uniform(int colorCount)
        {
            return new SpawnTable(colorCount, null);
        }

        public static SpawnTable For(LevelData level)
        {
            return new SpawnTable(level.colorCount, level.spawnWeights);
        }

        public int Pick(uint value)
        {
            if (IsUniform)
            {
                return RefillSequence.Scale(value, ColorCount);
            }

            var pick = RefillSequence.Scale(value, _cumulative[_cumulative.Length - 1]);
            var color = 0;
            while (pick >= _cumulative[color])
            {
                color++;
            }

            return color;
        }
    }
}
