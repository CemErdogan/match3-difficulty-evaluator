using Match3.Levels.Runtime;

namespace Agents.Learning.Runtime
{
    public interface ILevelProvider
    {
        (LevelData level, ulong seed, int episode) Next();
    }
}
