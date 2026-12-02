using System.Collections.Generic;
using Match3.Boards.Runtime;
using Match3.Items.Runtime;

namespace Match3.Mechanics.Runtime
{
    public sealed class MatchGroup
    {
        public MatchGroup(int color, IReadOnlyList<CellPosition> cells, int longestHorizontalRun, int longestVerticalRun)
        {
            Color = color;
            Cells = cells;
            LongestHorizontalRun = longestHorizontalRun;
            LongestVerticalRun = longestVerticalRun;
        }

        public int Color { get; }
        public IReadOnlyList<CellPosition> Cells { get; }
        public int LongestHorizontalRun { get; }
        public int LongestVerticalRun { get; }

        public ItemType? SpecialToCreate
        {
            get
            {
                var longest = LongestHorizontalRun > LongestVerticalRun ? LongestHorizontalRun : LongestVerticalRun;
                if (longest >= MatchRules.DiscoRunLength)
                {
                    return ItemType.Disco;
                }

                if (LongestHorizontalRun >= MatchRules.MinRunLength && LongestVerticalRun >= MatchRules.MinRunLength)
                {
                    return ItemType.Bomb;
                }

                if (LongestHorizontalRun == MatchRules.RocketRunLength)
                {
                    return ItemType.RocketHorizontal;
                }

                if (LongestVerticalRun == MatchRules.RocketRunLength)
                {
                    return ItemType.RocketVertical;
                }

                return null;
            }
        }

        public CellPosition SpawnCell(CellPosition? preferredA, CellPosition? preferredB)
        {
            foreach (var cell in Cells)
            {
                if (preferredA.HasValue && cell == preferredA.Value)
                {
                    return cell;
                }
            }

            foreach (var cell in Cells)
            {
                if (preferredB.HasValue && cell == preferredB.Value)
                {
                    return cell;
                }
            }

            return Cells[Cells.Count / 2];
        }
    }
}
