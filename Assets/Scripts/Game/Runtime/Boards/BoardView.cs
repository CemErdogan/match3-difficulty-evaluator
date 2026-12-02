using System.Collections.Generic;
using Game.Motion.Runtime;
using Match3.Boards.Runtime;
using Match3.Items.Runtime;
using Match3.Sessions.Runtime;
using UnityEngine;

namespace Game.Boards.Runtime
{
    public class BoardView : MonoBehaviour
    {
        [SerializeField] private TileView tilePrefab;
        [SerializeField] private SpriteRenderer cellPrefab;
        [SerializeField] private TileSprites sprites;
        [SerializeField] private ViewSettings settings;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private SpriteRenderer backdrop;

        private readonly Dictionary<CellPosition, TileView> _tiles = new();
        private readonly List<SpriteRenderer> _cells = new();
        private readonly Stack<TileView> _pool = new();
        private Board _board;
        private Vector3 _origin;

        public bool IsAnimating { get; private set; }
        public Camera ViewCamera => viewCamera;

        public void Show(GameSession session)
        {
            Clear();
            _board = session.Board;
            var size = settings.CellSize;
            _origin = new Vector3(-(_board.Width - 1) * size * 0.5f, -(_board.Height - 1) * size * 0.5f, 0f);
            foreach (var cell in _board.PlayableCells())
            {
                var background = Instantiate(cellPrefab, transform);
                background.transform.position = CellToWorld(cell);
                background.color = settings.CellTint;
                _cells.Add(background);
                Place(cell, _board.Get(cell));
            }

            FitCamera();
        }

        public Vector3 CellToWorld(CellPosition cell)
        {
            return _origin + new Vector3(cell.X, cell.Y, 0f) * settings.CellSize;
        }

        public bool TryWorldToCell(Vector3 world, out CellPosition cell)
        {
            var local = (world - _origin) / settings.CellSize;
            cell = new CellPosition(Mathf.RoundToInt(local.x), Mathf.RoundToInt(local.y));
            return _board != null && _board.IsPlayable(cell);
        }

        public async Awaitable Play(MoveResolution resolution)
        {
            IsAnimating = true;
            try
            {
                foreach (var step in resolution.Steps)
                {
                    switch (step)
                    {
                        case SwapStep swap:
                            await AnimateSwap(swap.Move);
                            break;
                        case ClearStep clear:
                            await AnimateClear(clear);
                            break;
                        case GravityStep gravity:
                            await AnimateGravity(gravity);
                            break;
                        case ShuffleStep shuffle:
                            await AnimateShuffle(shuffle.BoardAfter);
                            break;
                    }
                }
            }
            finally
            {
                IsAnimating = false;
            }
        }

        public async Awaitable PlayRejectedSwap(Move move)
        {
            if (!_tiles.TryGetValue(move.From, out var a) || !_tiles.TryGetValue(move.To, out var b))
            {
                return;
            }

            IsAnimating = true;
            try
            {
                var fromPosition = CellToWorld(move.From);
                var toPosition = CellToWorld(move.To);
                await Tween.Run(settings.SwapSeconds * 2f, elapsed =>
                {
                    var t = Tween.EaseOutCubic(1f - Mathf.Abs(1f - elapsed / settings.SwapSeconds));
                    a.transform.position = Vector3.Lerp(fromPosition, toPosition, t);
                    b.transform.position = Vector3.Lerp(toPosition, fromPosition, t);
                });
                a.transform.position = fromPosition;
                b.transform.position = toPosition;
            }
            finally
            {
                IsAnimating = false;
            }
        }

        private async Awaitable AnimateSwap(Move move)
        {
            var a = _tiles[move.From];
            var b = _tiles[move.To];
            var fromPosition = CellToWorld(move.From);
            var toPosition = CellToWorld(move.To);
            await Tween.Run(settings.SwapSeconds, elapsed =>
            {
                var t = Tween.EaseOutCubic(elapsed / settings.SwapSeconds);
                a.transform.position = Vector3.Lerp(fromPosition, toPosition, t);
                b.transform.position = Vector3.Lerp(toPosition, fromPosition, t);
            });
            _tiles[move.From] = b;
            _tiles[move.To] = a;
        }

        private async Awaitable AnimateClear(ClearStep clear)
        {
            var leaving = new List<TileView>(clear.Cleared.Count);
            foreach (var cleared in clear.Cleared)
            {
                if (_tiles.Remove(cleared.Cell, out var view))
                {
                    leaving.Add(view);
                }
            }

            var baseScale = Vector3.one * settings.TileScale;
            await Tween.Run(settings.ClearSeconds, elapsed =>
            {
                var t = Tween.EaseInQuad(elapsed / settings.ClearSeconds);
                foreach (var view in leaving)
                {
                    view.transform.localScale = baseScale * (1f - t);
                    view.SetAlpha(1f - t);
                }
            });

            foreach (var view in leaving)
            {
                Release(view);
            }

            var popping = new List<TileView>(clear.Created.Count);
            foreach (var created in clear.Created)
            {
                popping.Add(Place(created.Cell, created.Item));
            }

            if (popping.Count == 0)
            {
                return;
            }

            await Tween.Run(settings.PopSeconds, elapsed =>
            {
                var t = Tween.EaseOutBack(elapsed / settings.PopSeconds);
                foreach (var view in popping)
                {
                    view.transform.localScale = baseScale * t;
                }
            });
        }

        private async Awaitable AnimateGravity(GravityStep gravity)
        {
            var moves = new List<(TileView view, Vector3 from, Vector3 to, float delay, float duration)>();
            var longest = 0f;
            foreach (var fall in gravity.Falls)
            {
                var view = _tiles[fall.From];
                _tiles.Remove(fall.From);
                _tiles[fall.To] = view;
                AddFall(moves, view, CellToWorld(fall.From), CellToWorld(fall.To), 0f, ref longest);
            }

            foreach (var spawn in gravity.Spawns)
            {
                var view = Place(spawn.Cell, spawn.Item);
                var start = CellToWorld(new CellPosition(spawn.Cell.X, _board.Height + spawn.StackIndex));
                view.transform.position = start;
                AddFall(moves, view, start, CellToWorld(spawn.Cell), spawn.StackIndex * settings.SpawnStagger, ref longest);
            }

            await Tween.Run(longest, elapsed =>
            {
                foreach (var (view, from, to, delay, duration) in moves)
                {
                    var t = Tween.EaseInQuad((elapsed - delay) / duration);
                    view.transform.position = Vector3.Lerp(from, to, t);
                }
            });
        }

        private void AddFall(List<(TileView, Vector3, Vector3, float, float)> moves, TileView view, Vector3 from, Vector3 to, float delay, ref float longest)
        {
            var cells = Vector3.Distance(from, to) / settings.CellSize;
            var duration = Mathf.Max(settings.MinFallSeconds, cells * settings.FallSecondsPerCell);
            moves.Add((view, from, to, delay, duration));
            longest = Mathf.Max(longest, delay + duration);
        }

        private async Awaitable AnimateShuffle(Board boardAfter)
        {
            var views = new List<TileView>(_tiles.Values);
            await Tween.Run(settings.ShuffleSeconds * 0.5f, elapsed =>
            {
                var t = elapsed / (settings.ShuffleSeconds * 0.5f);
                foreach (var view in views)
                {
                    view.SetAlpha(1f - t);
                }
            });

            foreach (var view in views)
            {
                Release(view);
            }

            _tiles.Clear();
            foreach (var cell in boardAfter.PlayableCells())
            {
                Place(cell, boardAfter.Get(cell)).SetAlpha(0f);
            }

            var fresh = new List<TileView>(_tiles.Values);
            await Tween.Run(settings.ShuffleSeconds * 0.5f, elapsed =>
            {
                var t = elapsed / (settings.ShuffleSeconds * 0.5f);
                foreach (var view in fresh)
                {
                    view.SetAlpha(t);
                }
            });
        }

        private TileView Place(CellPosition cell, Item item)
        {
            var view = _pool.Count > 0 ? _pool.Pop() : Instantiate(tilePrefab, transform);
            view.gameObject.SetActive(true);
            view.Show(item, sprites);
            view.transform.position = CellToWorld(cell);
            view.transform.localScale = Vector3.one * settings.TileScale;
            _tiles[cell] = view;
            return view;
        }

        private void Release(TileView view)
        {
            view.gameObject.SetActive(false);
            _pool.Push(view);
        }

        private void Clear()
        {
            foreach (var view in _tiles.Values)
            {
                Release(view);
            }

            _tiles.Clear();
            foreach (var cell in _cells)
            {
                Destroy(cell.gameObject);
            }

            _cells.Clear();
        }

        private void FitCamera()
        {
            var size = settings.CellSize;
            var halfHeight = _board.Height * size * 0.5f + settings.BoardMarginCells * size;
            var halfWidth = _board.Width * size * 0.5f + settings.BoardMarginCells * size;
            var hud = settings.HudMarginCells * size;
            viewCamera.orthographicSize = Mathf.Max(halfHeight + hud * 0.5f, halfWidth / viewCamera.aspect);
            viewCamera.transform.position = new Vector3(0f, hud * 0.5f, viewCamera.transform.position.z);
            viewCamera.backgroundColor = settings.Background;
            var height = viewCamera.orthographicSize * 2f;
            var extent = backdrop.sprite.bounds.size;
            var scale = Mathf.Max(height * viewCamera.aspect / extent.x, height / extent.y);
            var center = viewCamera.transform.position;
            backdrop.transform.position = new Vector3(center.x, center.y, 0f);
            backdrop.transform.localScale = Vector3.one * scale;
        }
    }
}
