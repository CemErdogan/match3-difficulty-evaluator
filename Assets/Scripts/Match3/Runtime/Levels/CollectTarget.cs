using System;

namespace Match3.Levels.Runtime
{
    [Serializable]
    public class CollectTarget
    {
        public int color;
        public int count;

        public CollectTarget()
        {
        }

        public CollectTarget(int color, int count)
        {
            this.color = color;
            this.count = count;
        }
    }
}
