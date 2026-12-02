using System.Collections.Generic;
using Agents.Boards.Runtime;
using NUnit.Framework;

namespace Agents.Tests
{
    public class ActionMaskTests
    {
        [Test]
        public void EnabledIndices_EqualValidNonTapMoves()
        {
            foreach (var (name, session) in AgentTestSessions.All())
            {
                var expected = new HashSet<int>();
                foreach (var move in session.ValidMoves)
                {
                    if (!move.IsTap)
                    {
                        expected.Add(SessionBoard.ToAgentMove(move, SessionBoard.MaxSize).MoveIndex);
                    }
                }

                if (expected.Count == 0)
                {
                    expected.Add(ActionIndexes.Count - 1);
                }

                using var harness = new SessionBoardHarness(session);
                var enabled = harness.WriteMask().EnabledIndices();
                Assert.That(enabled, Is.EquivalentTo(expected), name);
            }
        }

        [Test]
        public void SmallLevel_NeverEnablesIndexesOutsideTheBoard()
        {
            foreach (var (levelName, level) in AgentTestSessions.Levels())
            {
                var session = AgentTestSessions.Create(level, 3UL);
                using var harness = new SessionBoardHarness(session);
                foreach (var index in harness.WriteMask().EnabledIndices())
                {
                    var move = Unity.MLAgents.Integrations.Match3.Move.FromMoveIndex(index, SessionBoard.MaxSize);
                    Assert.That(move.InRangeForBoard(harness.Board.GetCurrentBoardSize()), Is.True, $"{levelName}: index {index}");
                }
            }
        }

        [Test]
        public void SessionBoard_ReportsCurrentSize()
        {
            foreach (var (name, level) in AgentTestSessions.Levels())
            {
                using var harness = new SessionBoardHarness(AgentTestSessions.Create(level, 5UL));
                var size = harness.Board.GetCurrentBoardSize();
                Assert.That((size.Columns, size.Rows), Is.EqualTo((level.width, level.height)), name);
            }
        }
    }
}
