using Match3.Levels.Runtime;

namespace Match3.Tests
{
    public static class TestLevels
    {
        public static LevelData Score(int width = 8, int height = 8, int colors = 5, int moves = 20, int target = 3000)
        {
            return new LevelData
            {
                id = "test-score",
                width = width,
                height = height,
                colorCount = colors,
                moveLimit = moves,
                goalType = GoalType.Score,
                targetScore = target
            };
        }

        public static LevelData Collect(int color, int count, int moves = 20)
        {
            return new LevelData
            {
                id = "test-collect",
                width = 8,
                height = 8,
                colorCount = 5,
                moveLimit = moves,
                goalType = GoalType.Collect,
                collectTargets = new[] { new CollectTarget(color, count) }
            };
        }
    }
}
