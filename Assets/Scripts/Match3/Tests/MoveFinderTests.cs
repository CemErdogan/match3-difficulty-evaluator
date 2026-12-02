using Match3.Boards.Runtime;
using Match3.Mechanics.Runtime;
using NUnit.Framework;

namespace Match3.Tests
{
    public class MoveFinderTests
    {
        [Test]
        public void IsValid_True_WhenSwapCreatesMatch()
        {
            var board = Board.FromRows(
                "1234",
                "0010");
            Assert.That(MoveFinder.IsValid(board, new Move(2, 0, 3, 0)), Is.True);
        }

        [Test]
        public void IsValid_False_WhenSwapCreatesNothing()
        {
            var board = Board.FromRows(
                "1234",
                "0120");
            Assert.That(MoveFinder.IsValid(board, new Move(0, 0, 1, 0)), Is.False);
        }

        [Test]
        public void IsValid_False_ForHole()
        {
            var board = Board.FromRows("00#0");
            Assert.That(MoveFinder.IsValid(board, new Move(2, 0, 3, 0)), Is.False);
        }

        [Test]
        public void IsValid_DoesNotMutateBoard()
        {
            var board = Board.FromRows("1234", "0010");
            var before = board.Clone();
            MoveFinder.IsValid(board, new Move(2, 0, 3, 0));
            Assert.That(board.SameItemsAs(before), Is.True);
        }

        [Test]
        public void ValidMoves_ListsEachSwapOnce()
        {
            var board = Board.FromRows(
                "1212",
                "0010");
            var moves = MoveFinder.ValidMoves(board);
            Assert.That(moves, Is.Unique);
            Assert.That(moves, Does.Contain(new Move(2, 0, 3, 0)));
        }
    }
}
