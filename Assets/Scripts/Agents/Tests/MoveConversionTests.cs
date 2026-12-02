using System;
using Agents.Boards.Runtime;
using Match3.Boards.Runtime;
using NUnit.Framework;
using AgentMove = Unity.MLAgents.Integrations.Match3.Move;
using BoardMove = Match3.Boards.Runtime.Move;

namespace Agents.Tests
{
    public class MoveConversionTests
    {
        private const int TapX = 2;
        private const int TapY = 3;

        [Test]
        public void EveryValidSwap_SurvivesRoundTrip()
        {
            var checkedMoves = 0;
            foreach (var (name, session) in AgentTestSessions.All())
            {
                foreach (var move in session.ValidMoves)
                {
                    if (move.IsTap)
                    {
                        continue;
                    }

                    var agentMove = SessionBoard.ToAgentMove(move, SessionBoard.MaxSize);
                    var back = SessionBoard.ToBoardMove(agentMove);
                    Assert.That(back.Normalized(), Is.EqualTo(move.Normalized()), $"{name}: {move}");
                    Assert.That(back.IsTap, Is.False, name);
                    checkedMoves++;
                }
            }

            Assert.That(checkedMoves, Is.GreaterThan(0));
        }

        [Test]
        public void ConvertedMove_MatchesAgentCoordinates()
        {
            foreach (var (name, session) in AgentTestSessions.All())
            {
                foreach (var move in session.ValidMoves)
                {
                    if (move.IsTap)
                    {
                        continue;
                    }

                    var normalized = move.Normalized();
                    var agentMove = SessionBoard.ToAgentMove(move, SessionBoard.MaxSize);
                    Assert.That(agentMove.Row, Is.EqualTo(normalized.From.Y), name);
                    Assert.That(agentMove.Column, Is.EqualTo(normalized.From.X), name);
                    var (otherRow, otherColumn) = agentMove.OtherCell();
                    Assert.That((otherColumn, otherRow), Is.EqualTo((normalized.To.X, normalized.To.Y)), name);

                    var fromIndex = AgentMove.FromMoveIndex(agentMove.MoveIndex, SessionBoard.MaxSize);
                    Assert.That((fromIndex.Row, fromIndex.Column, fromIndex.Direction), Is.EqualTo((agentMove.Row, agentMove.Column, agentMove.Direction)), name);
                }
            }
        }

        [Test]
        public void ReversedSwap_ConvertsToSameIndex()
        {
            var forward = new BoardMove(1, 1, 2, 1);
            var reversed = new BoardMove(2, 1, 1, 1);
            Assert.That(SessionBoard.ToAgentMove(reversed, SessionBoard.MaxSize).MoveIndex, Is.EqualTo(SessionBoard.ToAgentMove(forward, SessionBoard.MaxSize).MoveIndex));
            var down = new BoardMove(1, 2, 1, 1);
            var up = new BoardMove(1, 1, 1, 2);
            Assert.That(SessionBoard.ToAgentMove(down, SessionBoard.MaxSize).MoveIndex, Is.EqualTo(SessionBoard.ToAgentMove(up, SessionBoard.MaxSize).MoveIndex));
        }

        [Test]
        public void Tap_Throws()
        {
            Assert.Throws<ArgumentException>(() => SessionBoard.ToAgentMove(BoardMove.Tap(TapX, TapY), SessionBoard.MaxSize));
        }
    }
}
