using Match3.Boards.Runtime;

namespace Match3.Mechanics.Runtime
{
    public readonly struct ItemFall
    {
        public readonly CellPosition From;
        public readonly CellPosition To;

        public ItemFall(CellPosition from, CellPosition to)
        {
            From = from;
            To = to;
        }
    }
}
