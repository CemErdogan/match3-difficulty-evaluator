using System;
using System.Collections.Generic;
using System.Text;
using Match3.Items.Runtime;
using Match3.Levels.Runtime;

namespace Match3.Boards.Runtime
{
    public sealed class Board
    {
        private const char HoleSymbol = LevelLimits.HoleSymbol;
        private const char EmptySymbol = '.';

        private readonly Cell[] _cells;
        private readonly Cell[] _bottomCells;
        private readonly Item[] _items;

        public Board(int width, int height, IEnumerable<int> holeIndices = null)
        {
            if (width <= 0 || height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(width), "Board dimensions must be positive.");
            }

            Width = width;
            Height = height;
            _items = new Item[width * height];
            var playable = new bool[width * height];
            Array.Fill(playable, true);
            if (holeIndices != null)
            {
                foreach (var index in holeIndices)
                {
                    playable[index] = false;
                }
            }

            _cells = new Cell[width * height];
            _bottomCells = new Cell[width];
            for (var x = 0; x < width; x++)
            {
                Cell below = null;
                for (var y = 0; y < height; y++)
                {
                    var index = Index(x, y);
                    if (!playable[index])
                    {
                        continue;
                    }

                    var cell = new Cell(new CellPosition(x, y), index);
                    if (below == null)
                    {
                        _bottomCells[x] = cell;
                    }
                    else
                    {
                        below.Above = cell;
                    }

                    _cells[index] = cell;
                    below = cell;
                }
            }

            Cells = BuildPlayableList(_cells);
        }

        private Board(Board source)
        {
            Width = source.Width;
            Height = source.Height;
            _cells = source._cells;
            _bottomCells = source._bottomCells;
            Cells = source.Cells;
            _items = (Item[])source._items.Clone();
        }

        public int Width { get; }
        public int Height { get; }
        public IReadOnlyList<Cell> Cells { get; }
        public bool IsInside(int x, int y)
        {
            return x >= 0 && y >= 0 && x < Width && y < Height;
        }

        public bool IsInside(CellPosition position)
        {
            return IsInside(position.X, position.Y);
        }

        public bool IsPlayable(int x, int y)
        {
            return IsInside(x, y) && _cells[Index(x, y)] != null;
        }

        public bool IsPlayable(CellPosition position)
        {
            return IsPlayable(position.X, position.Y);
        }

        public Cell BottomCell(int x)
        {
            return _bottomCells[x];
        }

        public Item Get(int x, int y)
        {
            return IsInside(x, y) ? _items[Index(x, y)] : null;
        }

        public Item Get(CellPosition position)
        {
            return Get(position.X, position.Y);
        }

        public Item Get(Cell cell)
        {
            return _items[cell.Index];
        }

        public bool HasItem(int x, int y)
        {
            return Get(x, y) != null;
        }

        public bool HasItem(CellPosition position)
        {
            return Get(position) != null;
        }

        public int ColorAt(int x, int y)
        {
            var item = Get(x, y);
            return item?.Color ?? Item.NoColor;
        }

        public void Set(int x, int y, Item item)
        {
            if (!IsPlayable(x, y))
            {
                throw new InvalidOperationException($"Cell ({x},{y}) is not playable.");
            }

            _items[Index(x, y)] = item;
        }

        public void Set(CellPosition position, Item item)
        {
            Set(position.X, position.Y, item);
        }

        public void Set(Cell cell, Item item)
        {
            _items[cell.Index] = item;
        }

        public void Swap(CellPosition a, CellPosition b)
        {
            var ia = Index(a.X, a.Y);
            var ib = Index(b.X, b.Y);
            (_items[ia], _items[ib]) = (_items[ib], _items[ia]);
        }

        public IEnumerable<CellPosition> PlayableCells()
        {
            foreach (var cell in Cells)
            {
                yield return cell.Position;
            }
        }

        public Board Clone()
        {
            return new Board(this);
        }

        public bool SameItemsAs(Board other)
        {
            if (other.Width != Width || other.Height != Height)
            {
                return false;
            }

            for (var i = 0; i < _items.Length; i++)
            {
                if (_items[i] != other._items[i] || (_cells[i] == null) != (other._cells[i] == null))
                {
                    return false;
                }
            }

            return true;
        }

        public static Board FromRows(params string[] rowsTopToBottom)
        {
            var height = rowsTopToBottom.Length;
            var width = rowsTopToBottom[0].Length;
            var holes = new List<int>();
            for (var row = 0; row < height; row++)
            {
                var y = height - 1 - row;
                for (var x = 0; x < width; x++)
                {
                    if (rowsTopToBottom[row][x] == HoleSymbol)
                    {
                        holes.Add(y * width + x);
                    }
                }
            }

            var board = new Board(width, height, holes);
            for (var row = 0; row < height; row++)
            {
                var y = height - 1 - row;
                for (var x = 0; x < width; x++)
                {
                    var symbol = rowsTopToBottom[row][x];
                    if (symbol == HoleSymbol || symbol == EmptySymbol)
                    {
                        continue;
                    }

                    board.Set(x, y, ItemFactory.FromSymbol(symbol));
                }
            }

            return board;
        }

        public override string ToString()
        {
            var builder = new StringBuilder();
            for (var y = Height - 1; y >= 0; y--)
            {
                for (var x = 0; x < Width; x++)
                {
                    var item = Get(x, y);
                    builder.Append(!IsPlayable(x, y) ? HoleSymbol : item == null ? EmptySymbol : item.Symbol);
                }

                builder.Append('\n');
            }

            return builder.ToString();
        }

        private int Index(int x, int y)
        {
            return y * Width + x;
        }

        private static IReadOnlyList<Cell> BuildPlayableList(Cell[] cells)
        {
            var list = new List<Cell>(cells.Length);
            foreach (var cell in cells)
            {
                if (cell != null)
                {
                    list.Add(cell);
                }
            }

            return list;
        }
    }
}
