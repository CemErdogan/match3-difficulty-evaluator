using Match3.Boards.Runtime;
using Match3.Items.Runtime;

namespace Match3.Sessions.Runtime
{
    public readonly struct ClearedItem
    {
        public readonly CellPosition Cell;
        public readonly Item Item;

        public ClearedItem(CellPosition cell, Item item)
        {
            Cell = cell;
            Item = item;
        }
    }
}
