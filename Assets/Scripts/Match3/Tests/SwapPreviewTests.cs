using Match3.Boards.Runtime;
using Match3.Mechanics.Runtime;
using NUnit.Framework;

namespace Match3.Tests
{
    public class SwapPreviewTests
    {
        [Test]
        public void InvalidSwap_HasNoOutcome()
        {
            var board = Board.FromRows("1234", "0120");
            Assert.That(SwapPreview.Evaluate(board, new Move(0, 0, 1, 0)).Matched, Is.Zero);
        }

        [Test]
        public void SimpleMatch_CountsThreeTilesOfTheMovedColor()
        {
            var board = Board.FromRows("1234", "0010");
            var outcome = SwapPreview.Evaluate(board, new Move(2, 0, 3, 0));
            Assert.That(outcome.Matched, Is.EqualTo(3));
            Assert.That((outcome.ColorB, outcome.MatchedB), Is.EqualTo((0, 3)));
            Assert.That(outcome.CreatesSpecial, Is.False);
        }

        [Test]
        public void RunOfFour_IsFlaggedAsSpecial()
        {
            var board = Board.FromRows("12341", "00010");
            var outcome = SwapPreview.Evaluate(board, new Move(4, 0, 3, 0));
            Assert.That(outcome.Matched, Is.EqualTo(4));
            Assert.That(outcome.CreatesSpecial, Is.True);
        }

        [Test]
        public void BothSidesCanMatch()
        {
            var board = Board.FromRows(
                "0011",
                "1100");
            var outcome = SwapPreview.Evaluate(board, new Move(1, 0, 1, 1));
            Assert.That(outcome.Matched, Is.GreaterThanOrEqualTo(3));
        }

        [Test]
        public void Evaluate_DoesNotMutateBoard()
        {
            var board = Board.FromRows("12341", "00010");
            var before = board.Clone();
            SwapPreview.Evaluate(board, new Move(4, 0, 3, 0));
            Assert.That(board.SameItemsAs(before), Is.True);
        }
    }
}
