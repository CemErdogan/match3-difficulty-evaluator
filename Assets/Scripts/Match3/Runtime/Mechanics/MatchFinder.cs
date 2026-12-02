using System.Collections.Generic;
using Match3.Boards.Runtime;
using Match3.Items.Runtime;

namespace Match3.Mechanics.Runtime
{
    public static class MatchFinder
    {
        public static List<MatchGroup> FindGroups(Board board)
        {
            var width = board.Width;
            var cellCount = width * board.Height;
            var parent = new int[cellCount];
            var horizontalRun = new int[cellCount];
            var verticalRun = new int[cellCount];
            var inRun = new bool[cellCount];
            for (var i = 0; i < cellCount; i++)
            {
                parent[i] = i;
            }

            for (var y = 0; y < board.Height; y++)
            {
                var x = 0;
                while (x < width)
                {
                    var length = RunLength(board, x, y, 1, 0);
                    if (length >= MatchRules.MinRunLength)
                    {
                        for (var k = 0; k < length; k++)
                        {
                            var index = y * width + x + k;
                            inRun[index] = true;
                            horizontalRun[index] = length;
                            Union(parent, y * width + x, index);
                        }
                    }

                    x += length > 0 ? length : 1;
                }
            }

            for (var x = 0; x < width; x++)
            {
                var y = 0;
                while (y < board.Height)
                {
                    var length = RunLength(board, x, y, 0, 1);
                    if (length >= MatchRules.MinRunLength)
                    {
                        for (var k = 0; k < length; k++)
                        {
                            var index = (y + k) * width + x;
                            inRun[index] = true;
                            verticalRun[index] = length;
                            Union(parent, y * width + x, index);
                        }
                    }

                    y += length > 0 ? length : 1;
                }
            }

            var groupsByRoot = new Dictionary<int, List<CellPosition>>();
            var roots = new List<int>();
            for (var i = 0; i < cellCount; i++)
            {
                if (!inRun[i])
                {
                    continue;
                }

                var root = Find(parent, i);
                if (!groupsByRoot.TryGetValue(root, out var cells))
                {
                    cells = new List<CellPosition>();
                    groupsByRoot[root] = cells;
                    roots.Add(root);
                }

                cells.Add(new CellPosition(i % width, i / width));
            }

            var groups = new List<MatchGroup>(roots.Count);
            foreach (var root in roots)
            {
                var cells = groupsByRoot[root];
                var longestHorizontal = 0;
                var longestVertical = 0;
                foreach (var cell in cells)
                {
                    var index = cell.Y * width + cell.X;
                    if (horizontalRun[index] > longestHorizontal)
                    {
                        longestHorizontal = horizontalRun[index];
                    }

                    if (verticalRun[index] > longestVertical)
                    {
                        longestVertical = verticalRun[index];
                    }
                }

                groups.Add(new MatchGroup(board.ColorAt(cells[0].X, cells[0].Y), cells, longestHorizontal, longestVertical));
            }

            return groups;
        }

        public static bool HasAnyMatch(Board board)
        {
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (RunLength(board, x, y, 1, 0) >= MatchRules.MinRunLength || RunLength(board, x, y, 0, 1) >= MatchRules.MinRunLength)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public static bool HasMatchThrough(Board board, CellPosition cell)
        {
            var color = board.ColorAt(cell.X, cell.Y);
            if (color == Item.NoColor)
            {
                return false;
            }

            var horizontal = 1 + Count(board, cell, color, -1, 0) + Count(board, cell, color, 1, 0);
            if (horizontal >= MatchRules.MinRunLength)
            {
                return true;
            }

            var vertical = 1 + Count(board, cell, color, 0, -1) + Count(board, cell, color, 0, 1);
            return vertical >= MatchRules.MinRunLength;
        }

        internal static int Count(Board board, CellPosition origin, int color, int dx, int dy)
        {
            var count = 0;
            var x = origin.X + dx;
            var y = origin.Y + dy;
            while (board.IsPlayable(x, y) && board.ColorAt(x, y) == color)
            {
                count++;
                x += dx;
                y += dy;
            }

            return count;
        }

        private static int RunLength(Board board, int x, int y, int dx, int dy)
        {
            if (!board.IsPlayable(x, y))
            {
                return 0;
            }

            var color = board.ColorAt(x, y);
            if (color == Item.NoColor)
            {
                return 1;
            }

            var length = 1;
            while (board.IsPlayable(x + dx * length, y + dy * length) && board.ColorAt(x + dx * length, y + dy * length) == color)
            {
                length++;
            }

            return length;
        }

        private static int Find(int[] parent, int i)
        {
            while (parent[i] != i)
            {
                parent[i] = parent[parent[i]];
                i = parent[i];
            }

            return i;
        }

        private static void Union(int[] parent, int a, int b)
        {
            var rootA = Find(parent, a);
            var rootB = Find(parent, b);
            if (rootA != rootB)
            {
                parent[rootB] = rootA;
            }
        }
    }
}
