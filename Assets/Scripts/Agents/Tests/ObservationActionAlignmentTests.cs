using Agents.Boards.Runtime;
using Match3.Policies.Runtime;
using Match3.Boards.Runtime;
using Match3.Levels.Runtime;
using Match3.Mechanics.Runtime;
using NUnit.Framework;
using AgentMove = Unity.MLAgents.Integrations.Match3.Move;
using Direction = Unity.MLAgents.Integrations.Match3.Direction;

namespace Agents.Tests
{
    public class ObservationActionAlignmentTests
    {
        [Test]
        public void PreviewChannels_PointAtEnabledActionsForThatSwap()
        {
            var checkedPreviews = 0;
            foreach (var (name, session) in AgentTestSessions.All())
            {
                using var harness = new SessionBoardHarness(session);
                var snapshot = SensorSnapshot.FromWriter(harness.Sensor);
                var mask = harness.WriteMask();
                for (var row = 0; row < LevelLimits.MaxRows; row++)
                {
                    for (var column = 0; column < LevelLimits.MaxColumns; column++)
                    {
                        if (snapshot[BoardSensor.PreviewRightChannel, row, column] > 0f)
                        {
                            AssertPoints(name, mask, column, row, Direction.Right, ActionIndexes.Right(column, row), column + 1, row);
                            checkedPreviews++;
                        }

                        if (snapshot[BoardSensor.PreviewUpChannel, row, column] > 0f)
                        {
                            AssertPoints(name, mask, column, row, Direction.Up, ActionIndexes.Up(column, row), column, row + 1);
                            checkedPreviews++;
                        }
                    }
                }
            }

            Assert.That(checkedPreviews, Is.GreaterThan(0));
        }

        [Test]
        public void PreviewChannels_CarryTheSimulatedValueOfEveryValidSwap()
        {
            foreach (var (name, session) in AgentTestSessions.All())
            {
                using var harness = new SessionBoardHarness(session);
                var snapshot = SensorSnapshot.FromWriter(harness.Sensor);
                var board = session.Board;
                var swapValues = new SimulatedSwapValues(session);
                for (var row = 0; row < LevelLimits.MaxRows; row++)
                {
                    for (var column = 0; column < LevelLimits.MaxColumns; column++)
                    {
                        AssertCell(name, snapshot, swapValues, board, column, row, column + 1, row, BoardSensor.PreviewRightChannel, BoardSensor.SpecialRightChannel);
                        AssertCell(name, snapshot, swapValues, board, column, row, column, row + 1, BoardSensor.PreviewUpChannel, BoardSensor.SpecialUpChannel);
                    }
                }
            }
        }

        [Test]
        public void ActionIndexFormula_MatchesAgentMoveIndexing()
        {
            for (var row = 0; row < LevelLimits.MaxRows; row++)
            {
                for (var column = 0; column < LevelLimits.MaxColumns; column++)
                {
                    if (column + 1 < LevelLimits.MaxColumns)
                    {
                        Assert.That(AgentMove.FromPositionAndDirection(row, column, Direction.Right, SessionBoard.MaxSize).MoveIndex, Is.EqualTo(ActionIndexes.Right(column, row)));
                    }

                    if (row + 1 < LevelLimits.MaxRows)
                    {
                        Assert.That(AgentMove.FromPositionAndDirection(row, column, Direction.Up, SessionBoard.MaxSize).MoveIndex, Is.EqualTo(ActionIndexes.Up(column, row)));
                    }
                }
            }
        }

        private static void AssertPoints(string name, RecordingActionMask mask, int column, int row, Direction direction, int index, int otherColumn, int otherRow)
        {
            var label = $"{name} cell ({column},{row}) {direction}";
            var fromApi = AgentMove.FromPositionAndDirection(row, column, direction, SessionBoard.MaxSize).MoveIndex;
            Assert.That(fromApi, Is.EqualTo(index), label);
            Assert.That(mask.IsEnabled(index), Is.True, label);
            var swap = SessionBoard.ToBoardMove(AgentMove.FromMoveIndex(index, SessionBoard.MaxSize));
            Assert.That(swap.Normalized(), Is.EqualTo(new Match3.Boards.Runtime.Move(column, row, otherColumn, otherRow).Normalized()), label);
        }

        private static void AssertCell(string name, SensorSnapshot snapshot, SimulatedSwapValues swapValues, Board board, int column, int row, int otherColumn, int otherRow, int valueChannel, int specialChannel)
        {
            var label = $"{name} cell ({column},{row}) to ({otherColumn},{otherRow})";
            var value = snapshot[valueChannel, row, column];
            var inside = board.IsInside(column, row) && board.IsInside(otherColumn, otherRow);
            if (!inside)
            {
                Assert.That(value, Is.Zero, label);
                return;
            }

            var move = new Match3.Boards.Runtime.Move(column, row, otherColumn, otherRow);
            Assert.That(value, Is.EqualTo(swapValues.ValueOf(move)), label);
            Assert.That(value > 0f, Is.EqualTo(swapValues.Contains(move)), label);
            var outcome = SwapPreview.Evaluate(board, move);
            Assert.That(snapshot[specialChannel, row, column] > 0f, Is.EqualTo(outcome.Matched > 0 && outcome.CreatesSpecial), label);
        }
    }
}
