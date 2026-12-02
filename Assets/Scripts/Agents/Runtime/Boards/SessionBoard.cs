using System;
using Match3.Boards.Runtime;
using Match3.Items.Runtime;
using Match3.Levels.Runtime;
using Match3.Sessions.Runtime;
using Unity.MLAgents.Integrations.Match3;
using BoardMove = Match3.Boards.Runtime.Move;
using AgentMove = Unity.MLAgents.Integrations.Match3.Move;

namespace Agents.Boards.Runtime
{
    public class SessionBoard : AbstractBoard
    {
        private const int EmptyCell = -1;

        public static readonly BoardSize MaxSize = new()
        {
            Rows = LevelLimits.MaxRows,
            Columns = LevelLimits.MaxColumns,
            NumCellTypes = LevelLimits.MaxColors,
            NumSpecialTypes = LevelLimits.SpecialItemTypeCount
        };

        public event Action<MoveResolution> MoveMade;

        public GameSession Session { get; set; }

        public override BoardSize GetMaxBoardSize()
        {
            return MaxSize;
        }

        public override BoardSize GetCurrentBoardSize()
        {
            if (Session == null)
            {
                return MaxSize;
            }

            return new BoardSize
            {
                Rows = Session.Board.Height,
                Columns = Session.Board.Width,
                NumCellTypes = MaxSize.NumCellTypes,
                NumSpecialTypes = MaxSize.NumSpecialTypes
            };
        }

        public override int GetCellType(int row, int col)
        {
            if (Session == null || !Session.Board.IsPlayable(col, row))
            {
                return EmptyCell;
            }

            return Session.Board.ColorAt(col, row);
        }

        public override int GetSpecialType(int row, int col)
        {
            if (Session == null || !Session.Board.IsPlayable(col, row))
            {
                return 0;
            }

            var item = Session.Board.Get(col, row);
            if (item is DiscoItem)
            {
                return LevelLimits.SpecialItemTypeCount;
            }

            return item is { IsSpecial: true } ? (int)item.Type : (int)ItemType.Cube;
        }

        public override bool IsMoveValid(AgentMove move)
        {
            return Session != null && Session.IsValid(ToBoardMove(move));
        }

        public override bool MakeMove(AgentMove move)
        {
            var boardMove = ToBoardMove(move);
            if (Session == null || !Session.IsValid(boardMove))
            {
                return false;
            }

            var resolution = Session.Apply(boardMove);
            MoveMade?.Invoke(resolution);
            return true;
        }

        public static AgentMove ToAgentMove(BoardMove move, BoardSize maxSize)
        {
            if (move.IsTap)
            {
                throw new ArgumentException(nameof(move));
            }

            var normalized = move.Normalized();
            var direction = normalized.To.X > normalized.From.X ? Direction.Right : Direction.Up;
            return AgentMove.FromPositionAndDirection(normalized.From.Y, normalized.From.X, direction, maxSize);
        }

        public static BoardMove ToBoardMove(AgentMove move)
        {
            var (otherRow, otherColumn) = move.OtherCell();
            return new BoardMove(new CellPosition(move.Column, move.Row), new CellPosition(otherColumn, otherRow));
        }
    }
}
