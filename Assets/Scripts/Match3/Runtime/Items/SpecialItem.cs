using System.Collections.Generic;
using Match3.Boards.Runtime;

namespace Match3.Items.Runtime
{
    public abstract class SpecialItem : Item
    {
        protected SpecialItem() : base(NoColor)
        {
        }

        public override bool IsSpecial => true;

        public abstract override void AddExplodingCells(Board board, CellPosition origin, List<CellPosition> cells);
    }
}
