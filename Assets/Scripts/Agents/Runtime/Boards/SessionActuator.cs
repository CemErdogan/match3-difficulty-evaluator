using System.Collections.Generic;
using Match3.Policies.Runtime;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Integrations.Match3;
using UnityEngine;
using BoardMove = Match3.Boards.Runtime.Move;

namespace Agents.Boards.Runtime
{
    public sealed class SessionActuator : IActuator, IHeuristicProvider
    {
        private const int Branch = 0;

        private readonly SessionBoard _board;
        private readonly BoardSize _maxSize;

        public SessionActuator(SessionBoard board, string name)
        {
            _board = board;
            _maxSize = board.GetMaxBoardSize();
            Name = name;
            ActionSpec = ActionSpec.MakeDiscrete(Move.NumPotentialMoves(_maxSize));
        }

        public ActionSpec ActionSpec { get; }
        public string Name { get; }
        public IPolicy Teacher { get; set; }

        public void OnActionReceived(ActionBuffers actions)
        {
            _board.MakeMove(Move.FromMoveIndex(actions.DiscreteActions[Branch], _maxSize));
        }

        public void WriteDiscreteActionMask(IDiscreteActionMask actionMask)
        {
            var current = _board.GetCurrentBoardSize();
            var move = Move.FromMoveIndex(0, _maxSize);
            var anyValid = false;
            var count = Move.NumPotentialMoves(_maxSize);
            for (var i = 0; i < count; i++)
            {
                var valid = move.InRangeForBoard(current) && _board.IsMoveValid(move);
                anyValid |= valid;
                if (!valid)
                {
                    actionMask.SetActionEnabled(Branch, i, false);
                }

                move.Next(_maxSize);
            }

            if (!anyValid)
            {
                actionMask.SetActionEnabled(Branch, count - 1, true);
            }
        }

        public void Heuristic(in ActionBuffers actionsOut)
        {
            var session = _board.Session;
            if (session == null)
            {
                return;
            }

            var swaps = new List<BoardMove>();
            foreach (var move in session.ValidMoves)
            {
                if (!move.IsTap)
                {
                    swaps.Add(move);
                }
            }

            var discrete = actionsOut.DiscreteActions;
            if (swaps.Count == 0)
            {
                discrete[Branch] = Move.NumPotentialMoves(_maxSize) - 1;
                return;
            }

            var choice = Teacher != null ? Teacher.Choose(session, swaps) : swaps[Random.Range(0, swaps.Count)];
            discrete[Branch] = SessionBoard.ToAgentMove(choice, _maxSize).MoveIndex;
        }

        public void ResetData()
        {
        }
    }
}
