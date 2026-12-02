using System;
using System.Collections.Generic;
using Match3.Boards.Runtime;
using Match3.Items.Runtime;
using Match3.Randomness.Runtime;

namespace Match3.Mechanics.Runtime
{
    public static class BoardGenerator
    {
        private static readonly (CellPosition first, CellPosition second)[] RunPartners =
        {
            (new CellPosition(-2, 0), new CellPosition(-1, 0)),
            (new CellPosition(-1, 0), new CellPosition(1, 0)),
            (new CellPosition(1, 0), new CellPosition(2, 0)),
            (new CellPosition(0, -2), new CellPosition(0, -1)),
            (new CellPosition(0, -1), new CellPosition(0, 1)),
            (new CellPosition(0, 1), new CellPosition(0, 2))
        };

        public static void Fill(Board board, int colorCount, Pcg32 random)
        {
            foreach (var cell in board.PlayableCells())
            {
                if (!board.HasItem(cell))
                {
                    board.Set(cell, ItemFactory.Cube(SafeColor(board, cell, colorCount, random)));
                }
            }

            EnsureValidMove(board, random);
        }

        public static void RemoveMatches(Board board, int colorCount, Pcg32 random)
        {
            foreach (var cell in board.PlayableCells())
            {
                var item = board.Get(cell);
                if (item is not CubeItem || !CompletesRun(board, cell, item.Color))
                {
                    continue;
                }

                board.Set(cell, ItemFactory.Cube(SafeColor(board, cell, colorCount, random)));
            }
        }

        public static void EnsureValidMove(Board board, Pcg32 random)
        {
            if (MoveFinder.HasAnyValidMove(board))
            {
                return;
            }

            var cells = board.Cells;
            var start = random.NextInt(cells.Count);
            for (var i = 0; i < cells.Count; i++)
            {
                if (TryPlantMove(board, cells[(start + i) % cells.Count].Position))
                {
                    return;
                }
            }

            throw new InvalidOperationException("No cell pattern can hold a valid move; the level layout is too constrained.");
        }

        private static bool TryPlantMove(Board board, CellPosition target)
        {
            if (!IsCube(board, target))
            {
                return false;
            }

            foreach (var direction in CellPosition.Directions)
            {
                var source = target + direction;
                if (!IsCube(board, source))
                {
                    continue;
                }

                var color = board.ColorAt(source.X, source.Y);
                if (board.ColorAt(target.X, target.Y) == color)
                {
                    continue;
                }

                foreach (var (firstOffset, secondOffset) in RunPartners)
                {
                    var first = target + firstOffset;
                    var second = target + secondOffset;
                    if (first == source || second == source || !IsCube(board, first) || !IsCube(board, second))
                    {
                        continue;
                    }

                    var firstBefore = board.Get(first);
                    var secondBefore = board.Get(second);
                    board.Set(first, ItemFactory.Cube(color));
                    board.Set(second, ItemFactory.Cube(color));
                    if (!MatchFinder.HasMatchThrough(board, first) && !MatchFinder.HasMatchThrough(board, second))
                    {
                        return true;
                    }

                    board.Set(first, firstBefore);
                    board.Set(second, secondBefore);
                }
            }

            return false;
        }

        private static int SafeColor(Board board, CellPosition cell, int colorCount, Pcg32 random)
        {
            var allowed = 0;
            for (var color = 0; color < colorCount; color++)
            {
                if (!CompletesRun(board, cell, color))
                {
                    allowed++;
                }
            }

            var pick = random.NextInt(allowed);
            for (var color = 0; color < colorCount; color++)
            {
                if (!CompletesRun(board, cell, color) && pick-- == 0)
                {
                    return color;
                }
            }

            throw new InvalidOperationException("A level needs at least three colours.");
        }

        private static bool IsCube(Board board, CellPosition cell)
        {
            return board.IsPlayable(cell) && board.Get(cell) is CubeItem;
        }

        private static bool CompletesRun(Board board, CellPosition cell, int color)
        {
            var left = Same(board, cell.X - 1, cell.Y, color) && Same(board, cell.X - 2, cell.Y, color);
            var below = Same(board, cell.X, cell.Y - 1, color) && Same(board, cell.X, cell.Y - 2, color);
            return left || below;
        }

        private static bool Same(Board board, int x, int y, int color)
        {
            return board.IsPlayable(x, y) && board.ColorAt(x, y) == color;
        }
    }
}
