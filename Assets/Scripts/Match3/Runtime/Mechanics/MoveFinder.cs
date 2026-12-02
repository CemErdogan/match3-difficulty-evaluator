using System.Collections.Generic;
using Match3.Boards.Runtime;
using Match3.Items.Runtime;

namespace Match3.Mechanics.Runtime
{
    public static class MoveFinder
    {
        public static bool IsValid(Board board, Move move)
        {
            if (move.IsTap)
            {
                return board.IsPlayable(move.From) && board.Get(move.From) is { IsSpecial: true };
            }

            if (!board.IsPlayable(move.From) || !board.IsPlayable(move.To))
            {
                return false;
            }

            var a = board.Get(move.From);
            var b = board.Get(move.To);
            if (a == null || b == null || a is BlockerItem || b is BlockerItem)
            {
                return false;
            }

            if (a.IsSpecial || b.IsSpecial)
            {
                return true;
            }

            if (a.Color == b.Color)
            {
                return false;
            }

            board.Swap(move.From, move.To);
            var valid = MatchFinder.HasMatchThrough(board, move.From) || MatchFinder.HasMatchThrough(board, move.To);
            board.Swap(move.From, move.To);
            return valid;
        }

        public static List<Move> ValidMoves(Board board)
        {
            var moves = new List<Move>();
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    var origin = new CellPosition(x, y);
                    if (IsValid(board, Move.Tap(origin)))
                    {
                        moves.Add(Move.Tap(origin));
                    }

                    TryAdd(board, moves, origin, new CellPosition(x + 1, y));
                    TryAdd(board, moves, origin, new CellPosition(x, y + 1));
                }
            }

            return moves;
        }

        public static bool HasAnyValidMove(Board board)
        {
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    var origin = new CellPosition(x, y);
                    if (board.IsInside(x + 1, y) && IsValid(board, new Move(origin, new CellPosition(x + 1, y))))
                    {
                        return true;
                    }

                    if (board.IsInside(x, y + 1) && IsValid(board, new Move(origin, new CellPosition(x, y + 1))))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static void TryAdd(Board board, List<Move> moves, CellPosition from, CellPosition to)
        {
            if (!board.IsInside(to))
            {
                return;
            }

            var move = new Move(from, to);
            if (IsValid(board, move))
            {
                moves.Add(move);
            }
        }
    }
}
