using System.Collections.Generic;
using Match3.Boards.Runtime;

namespace Match3.Items.Runtime
{
    public sealed class BombItem : SpecialItem
    {
        public const char BombSymbol = 'B';
        public const int Radius = 1;

        public BombItem()
        {
        }

        public override ItemType Type => ItemType.Bomb;
        public override char Symbol => BombSymbol;

        public override void AddExplodingCells(Board board, CellPosition origin, List<CellPosition> cells)
        {
            for (var dy = -Radius; dy <= Radius; dy++)
            {
                for (var dx = -Radius; dx <= Radius; dx++)
                {
                    cells.Add(new CellPosition(origin.X + dx, origin.Y + dy));
                }
            }
        }
    }
}
