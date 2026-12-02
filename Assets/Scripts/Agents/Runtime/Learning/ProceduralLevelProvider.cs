using Match3.Levels.Runtime;
using Match3.Randomness.Runtime;

namespace Agents.Learning.Runtime
{
    public sealed class ProceduralLevelProvider : ILevelProvider
    {
        private const string IdPrefix = "procedural-";

        private readonly ProceduralLevelGenerator _generator;
        private readonly Pcg32 _random;
        private int _episode;

        public ProceduralLevelProvider(ProceduralLevelSettings settings, ulong seed)
        {
            _generator = new ProceduralLevelGenerator(settings);
            _random = new Pcg32(seed);
        }

        public (LevelData level, ulong seed, int episode) Next()
        {
            var episode = _episode++;
            return (_generator.Generate(_random, IdPrefix + episode), _random.NextULong(), episode);
        }
    }
}
