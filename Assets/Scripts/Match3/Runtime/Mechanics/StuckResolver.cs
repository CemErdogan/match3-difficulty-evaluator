using System.Collections.Generic;
using Match3.Boards.Runtime;
using Match3.Items.Runtime;
using Match3.Randomness.Runtime;

namespace Match3.Mechanics.Runtime
{
    public static class StuckResolver
    {
        public static bool IsStuck(Board board)
        {
            return !MoveFinder.HasAnyValidMove(board);
        }

        public static void Shuffle(Board board, int colorCount, Pcg32 random)
        {
            var cubeCells = new List<CellPosition>();
            var cubes = new List<Item>();
            foreach (var cell in board.PlayableCells())
            {
                var item = board.Get(cell);
                if (item is CubeItem)
                {
                    cubeCells.Add(cell);
                    cubes.Add(item);
                }
            }

            for (var i = cubes.Count - 1; i > 0; i--)
            {
                var j = random.NextInt(i + 1);
                (cubes[i], cubes[j]) = (cubes[j], cubes[i]);
            }

            for (var i = 0; i < cubeCells.Count; i++)
            {
                board.Set(cubeCells[i], cubes[i]);
            }

            BoardGenerator.RemoveMatches(board, colorCount, random);
            BoardGenerator.EnsureValidMove(board, random);
        }
    }
}
