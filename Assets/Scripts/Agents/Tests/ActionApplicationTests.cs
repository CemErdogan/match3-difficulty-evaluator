using System.Collections.Generic;
using Agents.Boards.Runtime;
using Match3.Sessions.Runtime;
using NUnit.Framework;
using Unity.MLAgents.Actuators;

namespace Agents.Tests
{
    public class ActionApplicationTests
    {
        private const ulong Seed = 11UL;
        private const int IndexSamples = 6;

        [Test]
        public void EnabledIndex_AppliesExactSwap()
        {
            foreach (var (levelName, level) in AgentTestSessions.Levels())
            {
                var reference = AgentTestSessions.Create(level, Seed);
                var indices = new List<int>(new HashSet<int>(IndicesOf(reference)));
                indices.Sort();
                var step = System.Math.Max(1, indices.Count / IndexSamples);
                for (var i = 0; i < indices.Count; i += step)
                {
                    var index = indices[i];
                    var expectedMove = SessionBoard.ToBoardMove(Unity.MLAgents.Integrations.Match3.Move.FromMoveIndex(index, SessionBoard.MaxSize));
                    var expectedSession = AgentTestSessions.Create(level, Seed);
                    var expectedResolution = expectedSession.Apply(expectedMove);

                    using var harness = new SessionBoardHarness(AgentTestSessions.Create(level, Seed));
                    MoveResolution actual = null;
                    harness.Board.MoveMade += resolution => actual = resolution;
                    var movesBefore = harness.Session.MovesLeft;
                    harness.Actuator.OnActionReceived(new ActionBuffers(System.Array.Empty<float>(), new[] { index }));

                    var label = $"{levelName} index {index} move {expectedMove}";
                    Assert.That(actual, Is.Not.Null, label);
                    Assert.That(actual.Move.Normalized(), Is.EqualTo(expectedMove.Normalized()), label);
                    Assert.That(harness.Session.MovesLeft, Is.EqualTo(movesBefore - 1), label);
                    Assert.That(harness.Session.MovesLeft, Is.EqualTo(expectedSession.MovesLeft), label);
                    Assert.That(actual.ScoreGained, Is.EqualTo(expectedResolution.ScoreGained), label);
                    Assert.That(actual.TilesCleared, Is.EqualTo(expectedResolution.TilesCleared), label);
                    Assert.That(harness.Session.Score, Is.EqualTo(expectedSession.Score), label);
                    Assert.That(harness.Session.Board.SameItemsAs(expectedSession.Board), Is.True, label);
                }
            }
        }

        [Test]
        public void DisabledIndex_DoesNothing()
        {
            var session = AgentTestSessions.Create(AgentTestSessions.Sized(8, 8, 5), Seed);
            using var harness = new SessionBoardHarness(session);
            var enabled = harness.WriteMask().EnabledIndices();
            var disabled = -1;
            for (var i = 0; i < ActionIndexes.Count && disabled < 0; i++)
            {
                if (!enabled.Contains(i))
                {
                    disabled = i;
                }
            }

            Assert.That(disabled, Is.GreaterThanOrEqualTo(0));
            var movesBefore = session.MovesLeft;
            harness.Actuator.OnActionReceived(new ActionBuffers(System.Array.Empty<float>(), new[] { disabled }));
            Assert.That(session.MovesLeft, Is.EqualTo(movesBefore));
        }

        private static IEnumerable<int> IndicesOf(GameSession session)
        {
            foreach (var move in session.ValidMoves)
            {
                if (!move.IsTap)
                {
                    yield return SessionBoard.ToAgentMove(move, SessionBoard.MaxSize).MoveIndex;
                }
            }
        }
    }
}
