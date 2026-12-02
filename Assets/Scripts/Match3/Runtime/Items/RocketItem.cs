using System.Collections.Generic;
using Match3.Boards.Runtime;

namespace Match3.Items.Runtime
{
    public sealed class RocketItem : SpecialItem
    {
        public const char HorizontalSymbol = 'H';
        public const char VerticalSymbol = 'V';

        public RocketItem(bool horizontal)
        {
            IsHorizontal = horizontal;
        }

        public bool IsHorizontal { get; }
        public override ItemType Type => IsHorizontal ? ItemType.RocketHorizontal : ItemType.RocketVertical;
        public override char Symbol => IsHorizontal ? HorizontalSymbol : VerticalSymbol;

        public override void AddExplodingCells(Board board, CellPosition origin, List<CellPosition> cells)
        {
            if (IsHorizontal)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    cells.Add(new CellPosition(x, origin.Y));
                }

                return;
            }

            for (var y = 0; y < board.Height; y++)
            {
                cells.Add(new CellPosition(origin.X, y));
            }
        }
    }
}
