using System.Collections.Generic;
using Match3.Boards.Runtime;
using Match3.Randomness.Runtime;

namespace Match3.Items.Runtime
{
    public static class SpecialCombo
    {
        public const int RocketBombHalfWidth = 1;
        public const int DoubleBombRadius = 2;

        public static void AddExplodingCells(Item first, Item second, Board board, CellPosition center, Pcg32 random, List<CellPosition> cells)
        {
            if (first is DiscoItem && second is DiscoItem)
            {
                cells.AddRange(board.PlayableCells());
                return;
            }

            if (first is DiscoItem || second is DiscoItem)
            {
                AddDiscoCombo(first is DiscoItem ? second : first, board, random, cells);
                return;
            }

            var bombs = (first is BombItem ? 1 : 0) + (second is BombItem ? 1 : 0);
            switch (bombs)
            {
                case 0:
                    AddLines(board, center, 0, cells);
                    break;
                case 1:
                    AddLines(board, center, RocketBombHalfWidth, cells);
                    break;
                default:
                    AddSquare(center, DoubleBombRadius, cells);
                    break;
            }
        }

        private static void AddDiscoCombo(Item partner, Board board, Pcg32 random, List<CellPosition> cells)
        {
            var targets = new List<CellPosition>();
            DiscoItem.AddCubesOfColor(board, DiscoItem.MostCommonColor(board), targets);
            foreach (var target in targets)
            {
                if (partner is BombItem)
                {
                    AddSquare(target, BombItem.Radius, cells);
                    continue;
                }

                var horizontal = random.NextInt(2) == 0;
                ItemFactory.Rocket(horizontal).AddExplodingCells(board, target, cells);
            }
        }

        private static void AddLines(Board board, CellPosition center, int halfWidth, List<CellPosition> cells)
        {
            for (var offset = -halfWidth; offset <= halfWidth; offset++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    cells.Add(new CellPosition(x, center.Y + offset));
                }

                for (var y = 0; y < board.Height; y++)
                {
                    cells.Add(new CellPosition(center.X + offset, y));
                }
            }
        }

        private static void AddSquare(CellPosition center, int radius, List<CellPosition> cells)
        {
            for (var dy = -radius; dy <= radius; dy++)
            {
                for (var dx = -radius; dx <= radius; dx++)
                {
                    cells.Add(new CellPosition(center.X + dx, center.Y + dy));
                }
            }
        }
    }
}
