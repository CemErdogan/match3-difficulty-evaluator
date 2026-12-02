namespace Match3.Boards.Runtime
{
    public sealed class Cell
    {
        internal Cell(CellPosition position, int index)
        {
            Position = position;
            Index = index;
        }

        public CellPosition Position { get; }
        public int X => Position.X;
        public int Y => Position.Y;
        public int Index { get; }
        public Cell Above { get; internal set; }

        public override string ToString()
        {
            return Position.ToString();
        }
    }
}
