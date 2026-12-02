using System;

namespace Match3.Boards.Runtime
{
    public readonly struct CellPosition : IEquatable<CellPosition>
    {
        public static readonly CellPosition[] Directions =
        {
            new(1, 0), new(-1, 0), new(0, 1), new(0, -1)
        };

        public readonly int X;
        public readonly int Y;

        public CellPosition(int x, int y)
        {
            X = x;
            Y = y;
        }

        public bool IsAdjacentTo(CellPosition other)
        {
            return Math.Abs(X - other.X) + Math.Abs(Y - other.Y) == 1;
        }

        public bool Equals(CellPosition other)
        {
            return X == other.X && Y == other.Y;
        }

        public override bool Equals(object obj)
        {
            return obj is CellPosition other && Equals(other);
        }

        public override int GetHashCode()
        {
            return (X * 397) ^ Y;
        }

        public static CellPosition operator +(CellPosition left, CellPosition right)
        {
            return new CellPosition(left.X + right.X, left.Y + right.Y);
        }

        public static bool operator ==(CellPosition left, CellPosition right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(CellPosition left, CellPosition right)
        {
            return !left.Equals(right);
        }

        public override string ToString()
        {
            return $"({X},{Y})";
        }
    }
}
