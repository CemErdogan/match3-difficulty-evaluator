using Agents.Boards.Runtime;
using Match3.Levels.Runtime;

namespace Agents.Tests
{
    public static class ActionIndexes
    {
        public static int Right(int column, int row)
        {
            return row * (LevelLimits.MaxColumns - 1) + column;
        }

        public static int Up(int column, int row)
        {
            return (LevelLimits.MaxColumns - 1) * LevelLimits.MaxRows + row * LevelLimits.MaxColumns + column;
        }

        public static int Count => Unity.MLAgents.Integrations.Match3.Move.NumPotentialMoves(SessionBoard.MaxSize);
    }
}
