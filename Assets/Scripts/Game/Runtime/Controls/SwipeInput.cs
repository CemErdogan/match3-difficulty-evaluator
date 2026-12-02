using System;
using Game.Boards.Runtime;
using Match3.Boards.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Controls.Runtime
{
    public class SwipeInput : MonoBehaviour
    {
        [SerializeField] private BoardView board;
        [SerializeField] private ViewSettings settings;

        private bool _tracking;
        private CellPosition _start;
        private Vector3 _startWorld;

        public event Action<Move> MoveRequested;

        public bool Accepting { get; set; }

        private void Update()
        {
            var pointer = Pointer.current;
            if (pointer == null)
            {
                return;
            }

            var world = ToWorld(pointer.position.ReadValue());
            if (pointer.press.wasPressedThisFrame)
            {
                _tracking = Accepting && board.TryWorldToCell(world, out _start);
                _startWorld = world;
            }

            if (!_tracking)
            {
                return;
            }

            var released = !pointer.press.isPressed;
            var delta = world - _startWorld;
            var swiped = delta.magnitude >= settings.SwipeThresholdCells * settings.CellSize;
            if (!released && !swiped)
            {
                return;
            }

            _tracking = false;
            if (!Accepting)
            {
                return;
            }

            if (swiped)
            {
                var step = Mathf.Abs(delta.x) > Mathf.Abs(delta.y)
                    ? new CellPosition(Math.Sign(delta.x), 0)
                    : new CellPosition(0, Math.Sign(delta.y));
                MoveRequested?.Invoke(new Move(_start, _start + step));
                return;
            }

            MoveRequested?.Invoke(Move.Tap(_start));
        }

        private Vector3 ToWorld(Vector2 screen)
        {
            var world = board.ViewCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -board.ViewCamera.transform.position.z));
            world.z = 0f;
            return world;
        }
    }
}
