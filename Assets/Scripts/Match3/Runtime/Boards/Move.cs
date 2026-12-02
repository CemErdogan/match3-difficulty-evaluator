using System;

namespace Match3.Boards.Runtime
{
    public readonly struct Move : IEquatable<Move>
    {
        public readonly CellPosition From;
        public readonly CellPosition To;

        public Move(CellPosition from, CellPosition to)
        {
            if (!from.IsAdjacentTo(to))
            {
                throw new ArgumentException($"Cells {from} and {to} are not adjacent.");
            }

            From = from;
            To = to;
        }

        public Move(int fromX, int fromY, int toX, int toY) : this(new CellPosition(fromX, fromY), new CellPosition(toX, toY))
        {
        }

        private Move(CellPosition cell)
        {
            From = cell;
            To = cell;
        }

        public bool IsTap => From == To;

        public static Move Tap(CellPosition cell)
        {
            return new Move(cell);
        }

        public static Move Tap(int x, int y)
        {
            return new Move(new CellPosition(x, y));
        }

        public Move Normalized()
        {
            var fromFirst = IsTap || From.Y < To.Y || (From.Y == To.Y && From.X < To.X);
            return fromFirst ? this : new Move(To, From);
        }

        public bool Equals(Move other)
        {
            var a = Normalized();
            var b = other.Normalized();
            return a.From == b.From && a.To == b.To;
        }

        public override bool Equals(object obj)
        {
            return obj is Move other && Equals(other);
        }

        public override int GetHashCode()
        {
            var normalized = Normalized();
            return (normalized.From.GetHashCode() * 397) ^ normalized.To.GetHashCode();
        }

        public override string ToString()
        {
            return IsTap ? $"{From}!" : $"{From}->{To}";
        }
    }
}
