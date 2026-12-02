using System.Collections.Generic;
using Match3.Randomness.Runtime;

namespace Match3.Levels.Runtime
{
    public static class ValidationLevels
    {
        public const string IdFormat = "proc-{0:000}";

        public static List<LevelData> Generate(ProceduralLevelSettings settings, int seed, int count)
        {
            var generator = new ProceduralLevelGenerator(settings);
            var random = new Pcg32((ulong)seed);
            var levels = new List<LevelData>(count);
            for (var i = 0; i < count; i++)
            {
                levels.Add(generator.Generate(random, string.Format(IdFormat, i)));
            }

            return levels;
        }
    }
}
