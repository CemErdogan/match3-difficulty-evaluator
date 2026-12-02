using Match3.Episodes.Runtime;
using Match3.Levels.Runtime;

namespace Agents.Learning.Runtime
{
    public sealed class FixedLevelProvider : ILevelProvider
    {
        private readonly LevelData _level;
        private int _nextEpisode;

        public FixedLevelProvider(LevelData level, int firstEpisode)
        {
            _level = level;
            _nextEpisode = firstEpisode;
        }

        public (LevelData level, ulong seed, int episode) Next()
        {
            var episode = _nextEpisode++;
            return (_level, SeedSchedule.BoardSeed(_level.id, episode), episode);
        }
    }
}
