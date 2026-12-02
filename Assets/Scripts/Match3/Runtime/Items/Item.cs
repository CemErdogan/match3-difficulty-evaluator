using System.Collections.Generic;
using Match3.Boards.Runtime;

namespace Match3.Items.Runtime
{
    public abstract class Item
    {
        public const int NoColor = -1;

        protected Item(int color)
        {
            Color = color;
        }

        public int Color { get; }
        public abstract ItemType Type { get; }
        public abstract char Symbol { get; }
        public virtual bool IsSpecial => false;

        public virtual void AddExplodingCells(Board board, CellPosition origin, List<CellPosition> cells)
        {
        }

        public override string ToString()
        {
            return IsSpecial ? Symbol.ToString() : Color.ToString();
        }
    }
}
