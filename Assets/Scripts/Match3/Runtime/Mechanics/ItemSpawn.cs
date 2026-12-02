using Match3.Boards.Runtime;
using Match3.Items.Runtime;

namespace Match3.Mechanics.Runtime
{
    public readonly struct ItemSpawn
    {
        public readonly CellPosition Cell;
        public readonly Item Item;
        public readonly int StackIndex;

        public ItemSpawn(CellPosition cell, Item item, int stackIndex)
        {
            Cell = cell;
            Item = item;
            StackIndex = stackIndex;
        }
    }
}
