using System.Collections.Generic;
using Match3.Boards.Runtime;
using Match3.Items.Runtime;

namespace Match3.Mechanics.Runtime
{
    public static class FallAndFill
    {
        public static void Apply(Board board, SpawnTable spawnTable, RefillSequence refill, List<ItemFall> falls, List<ItemSpawn> spawns)
        {
            for (var x = 0; x < board.Width; x++)
            {
                var target = board.BottomCell(x);
                for (var cell = target; cell != null; cell = cell.Above)
                {
                    var item = board.Get(cell);
                    if (item == null)
                    {
                        continue;
                    }

                    if (cell != target)
                    {
                        board.Set(target, item);
                        board.Set(cell, null);
                        falls?.Add(new ItemFall(cell.Position, target.Position));
                    }

                    target = target.Above;
                }

                var stackIndex = 0;
                for (var cell = target; cell != null; cell = cell.Above)
                {
                    var item = ItemFactory.Cube(spawnTable.Pick(refill.Next(x)));
                    board.Set(cell, item);
                    spawns?.Add(new ItemSpawn(cell.Position, item, stackIndex++));
                }
            }
        }
    }
}
