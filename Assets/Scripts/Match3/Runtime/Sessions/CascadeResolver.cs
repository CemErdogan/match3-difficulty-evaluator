using System;
using System.Collections.Generic;
using Match3.Boards.Runtime;
using Match3.Items.Runtime;
using Match3.Mechanics.Runtime;
using Match3.Randomness.Runtime;

namespace Match3.Sessions.Runtime
{
    public sealed class CascadeResolver
    {
        private readonly SpawnTable _spawnTable;
        private readonly ScoringRules _scoring;
        private readonly bool _recordSteps;
        private readonly List<CellPosition> _exploding = new();
        private readonly Queue<CellPosition> _queue = new();
        private readonly List<ClearedItem> _spawns = new();
        private readonly List<ClearedItem> _damaged = new();
        private bool[] _marked = Array.Empty<bool>();

        public CascadeResolver(SpawnTable spawnTable, ScoringRules scoring, bool recordSteps)
        {
            _spawnTable = spawnTable;
            _scoring = scoring;
            _recordSteps = recordSteps;
        }

        public void Resolve(Board board, Pcg32 random, RefillSequence refill, MoveResolution resolution, int[] collected, int scoreBefore)
        {
            var score = scoreBefore;
            var cascade = 0;
            if (_marked.Length != board.Width * board.Height)
            {
                _marked = new bool[board.Width * board.Height];
            }

            var marked = _marked;
            var queue = _queue;
            var spawns = _spawns;
            queue.Clear();

            var swapActivates = IsSpecialMove(board, resolution.Move);
            while (true)
            {
                var groups = MatchFinder.FindGroups(board);
                if (groups.Count == 0 && !(cascade == 0 && swapActivates))
                {
                    break;
                }

                cascade++;
                Array.Clear(marked, 0, marked.Length);
                spawns.Clear();
                _damaged.Clear();
                if (cascade == 1 && swapActivates)
                {
                    ActivateMovedSpecials(board, random, resolution, marked, queue);
                }

                foreach (var group in groups)
                {
                    foreach (var cell in group.Cells)
                    {
                        Mark(board, cell, marked, queue);
                        MarkAdjacentBlockers(board, cell, marked, queue);
                    }

                    if (group.SpecialToCreate is not { } special)
                    {
                        continue;
                    }

                    var spawnCell = cascade == 1
                        ? group.SpawnCell(resolution.Move.To, resolution.Move.From)
                        : group.SpawnCell(null, null);
                    spawns.Add(new ClearedItem(spawnCell, ItemFactory.Create(special, group.Color)));
                }

                ExplodeSpecials(board, marked, queue, resolution);

                var cleared = _recordSteps ? new List<ClearedItem>() : null;
                var clearedCount = 0;
                for (var y = 0; y < board.Height; y++)
                {
                    for (var x = 0; x < board.Width; x++)
                    {
                        if (!marked[y * board.Width + x])
                        {
                            continue;
                        }

                        var item = board.Get(x, y);
                        cleared?.Add(new ClearedItem(new CellPosition(x, y), item));
                        if (item.Color != Item.NoColor)
                        {
                            collected[item.Color]++;
                        }

                        clearedCount++;
                        if (item is BlockerItem { Layers: > 1 } blocker)
                        {
                            var damaged = ItemFactory.Blocker(blocker.Layers - 1);
                            board.Set(x, y, damaged);
                            _damaged.Add(new ClearedItem(new CellPosition(x, y), damaged));
                            continue;
                        }

                        board.Set(x, y, null);
                    }
                }

                foreach (var spawn in spawns)
                {
                    board.Set(spawn.Cell, spawn.Item);
                }

                score += clearedCount * _scoring.pointsPerTile + spawns.Count * _scoring.pointsPerSpecialCreated;
                resolution.TilesCleared += clearedCount;
                resolution.SpecialsCreated += spawns.Count;
                if (_recordSteps)
                {
                    var created = new List<ClearedItem>(spawns);
                    created.AddRange(_damaged);
                    resolution.Add(new ClearStep(cascade, cleared, created, score));
                }

                FallAndFillWithSteps(board, refill, resolution);
            }

            resolution.Cascades = cascade;
            resolution.ScoreGained = score - scoreBefore;

            if (StuckResolver.IsStuck(board))
            {
                StuckResolver.Shuffle(board, _spawnTable.ColorCount, random);
                resolution.Shuffled = true;
                if (_recordSteps)
                {
                    resolution.Add(new ShuffleStep(board.Clone()));
                }
            }
        }

        private static bool IsSpecialMove(Board board, Move move)
        {
            return board.IsPlayable(move.From) && board.IsPlayable(move.To)
                && (board.Get(move.From)?.IsSpecial == true || board.Get(move.To)?.IsSpecial == true);
        }

        private void ActivateMovedSpecials(Board board, Pcg32 random, MoveResolution resolution, bool[] marked, Queue<CellPosition> queue)
        {
            var move = resolution.Move;
            if (move.IsTap)
            {
                Mark(board, move.From, marked, queue);
                return;
            }

            var moved = board.Get(move.To);
            var displaced = board.Get(move.From);
            if (!moved.IsSpecial || !displaced.IsSpecial)
            {
                var specialCell = moved.IsSpecial ? move.To : move.From;
                var partner = moved.IsSpecial ? displaced : moved;
                if (board.Get(specialCell) is DiscoItem)
                {
                    marked[specialCell.Y * board.Width + specialCell.X] = true;
                    resolution.SpecialsActivated++;
                    _exploding.Clear();
                    DiscoItem.AddCubesOfColor(board, partner.Color, _exploding);
                    foreach (var affected in _exploding)
                    {
                        Mark(board, affected, marked, queue);
                    }

                    return;
                }

                Mark(board, specialCell, marked, queue);
                return;
            }

            marked[move.To.Y * board.Width + move.To.X] = true;
            marked[move.From.Y * board.Width + move.From.X] = true;
            resolution.SpecialsActivated += 2;
            _exploding.Clear();
            SpecialCombo.AddExplodingCells(moved, displaced, board, move.To, random, _exploding);
            foreach (var affected in _exploding)
            {
                Mark(board, affected, marked, queue);
            }
        }

        private void ExplodeSpecials(Board board, bool[] marked, Queue<CellPosition> queue, MoveResolution resolution)
        {
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                var item = board.Get(cell);
                if (!item.IsSpecial)
                {
                    continue;
                }

                resolution.SpecialsActivated++;
                _exploding.Clear();
                item.AddExplodingCells(board, cell, _exploding);
                foreach (var affected in _exploding)
                {
                    Mark(board, affected, marked, queue);
                }
            }
        }

        private void FallAndFillWithSteps(Board board, RefillSequence refill, MoveResolution resolution)
        {
            var falls = _recordSteps ? new List<ItemFall>() : null;
            var spawned = _recordSteps ? new List<ItemSpawn>() : null;
            FallAndFill.Apply(board, _spawnTable, refill, falls, spawned);
            if (_recordSteps)
            {
                resolution.Add(new GravityStep(falls, spawned));
            }
        }

        private static void MarkAdjacentBlockers(Board board, CellPosition cell, bool[] marked, Queue<CellPosition> queue)
        {
            foreach (var direction in CellPosition.Directions)
            {
                var neighbour = cell + direction;
                if (board.Get(neighbour) is BlockerItem)
                {
                    Mark(board, neighbour, marked, queue);
                }
            }
        }

        private static void Mark(Board board, CellPosition cell, bool[] marked, Queue<CellPosition> queue)
        {
            if (!board.IsPlayable(cell) || !board.HasItem(cell))
            {
                return;
            }

            var index = cell.Y * board.Width + cell.X;
            if (marked[index])
            {
                return;
            }

            marked[index] = true;
            queue.Enqueue(cell);
        }
    }
}
