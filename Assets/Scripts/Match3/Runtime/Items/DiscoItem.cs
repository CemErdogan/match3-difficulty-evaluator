using System.Collections.Generic;
using Match3.Boards.Runtime;

namespace Match3.Items.Runtime
{
    public sealed class DiscoItem : SpecialItem
    {
        public const char DiscoSymbol = 'D';

        public override ItemType Type => ItemType.Disco;
        public override char Symbol => DiscoSymbol;

        public override void AddExplodingCells(Board board, CellPosition origin, List<CellPosition> cells)
        {
            cells.Add(origin);
            AddCubesOfColor(board, MostCommonColor(board), cells);
        }

        public static void AddCubesOfColor(Board board, int color, List<CellPosition> cells)
        {
            if (color == NoColor)
            {
                return;
            }

            foreach (var cell in board.PlayableCells())
            {
                if (board.Get(cell) is CubeItem cube && cube.Color == color)
                {
                    cells.Add(cell);
                }
            }
        }

        public static int MostCommonColor(Board board)
        {
            var counts = new int[ItemFactory.ColorCapacity];
            foreach (var cell in board.PlayableCells())
            {
                if (board.Get(cell) is CubeItem cube)
                {
                    counts[cube.Color]++;
                }
            }

            var best = NoColor;
            for (var color = 0; color < counts.Length; color++)
            {
                if (counts[color] > 0 && (best == NoColor || counts[color] > counts[best]))
                {
                    best = color;
                }
            }

            return best;
        }
    }
}
