using System.Linq;
using Match3.Boards.Runtime;
using Match3.Items.Runtime;
using Match3.Mechanics.Runtime;
using Match3.Randomness.Runtime;
using Match3.Sessions.Runtime;
using NUnit.Framework;

namespace Match3.Tests
{
    public class TapTests
    {
        private const int Colors = 5;

        private static MoveResolution Resolve(Board board, Move move)
        {
            var resolver = new CascadeResolver(SpawnTable.Uniform(Colors), new ScoringRules(), true);
            var resolution = new MoveResolution(move);
            resolver.Resolve(board, new Pcg32(1UL), new RefillSequence(1UL, board.Width), resolution, new int[Colors], 0);
            return resolution;
        }

        private static ClearStep FirstClear(MoveResolution resolution)
        {
            return resolution.Steps.OfType<ClearStep>().First();
        }

        [TestCase('B')]
        [TestCase('H')]
        [TestCase('V')]
        [TestCase('D')]
        public void IsValid_True_ForTapOnSpecial(char symbol)
        {
            var board = Board.FromRows("0" + symbol + "1");
            Assert.That(MoveFinder.IsValid(board, Move.Tap(1, 0)), Is.True);
        }

        [TestCase("010", 1)]
        [TestCase("0X1", 1)]
        [TestCase("0#1", 1)]
        public void IsValid_False_ForTapOnAnythingElse(string row, int x)
        {
            var board = Board.FromRows(row);
            Assert.That(MoveFinder.IsValid(board, Move.Tap(x, 0)), Is.False);
        }

        [Test]
        public void IsValid_False_ForTapOutsideTheBoard()
        {
            var board = Board.FromRows("B0");
            Assert.That(MoveFinder.IsValid(board, Move.Tap(5, 0)), Is.False);
        }

        [Test]
        public void TappedBomb_ClearsThreeByThreeArea()
        {
            var board = Board.FromRows(
                "01234",
                "12340",
                "23B01",
                "34012",
                "40123");
            var resolution = Resolve(board, Move.Tap(2, 2));
            var cleared = FirstClear(resolution).Cleared.Select(c => c.Cell).ToList();
            Assert.That(cleared, Has.Count.EqualTo(9));
            Assert.That(cleared.All(c => System.Math.Abs(c.X - 2) <= 1 && System.Math.Abs(c.Y - 2) <= 1), Is.True);
            Assert.That(resolution.SpecialsActivated, Is.EqualTo(1));
        }

        [Test]
        public void TappedHorizontalRocket_ClearsItsRow()
        {
            var board = Board.FromRows(
                "0123",
                "1H30",
                "2301");
            var resolution = Resolve(board, Move.Tap(1, 1));
            var cleared = FirstClear(resolution).Cleared.Select(c => c.Cell).ToList();
            Assert.That(cleared, Has.Count.EqualTo(4));
            Assert.That(cleared.All(c => c.Y == 1), Is.True);
        }

        [Test]
        public void TappedVerticalRocket_ClearsItsColumn()
        {
            var board = Board.FromRows(
                "0123",
                "1V30",
                "2301");
            var resolution = Resolve(board, Move.Tap(1, 1));
            var cleared = FirstClear(resolution).Cleared.Select(c => c.Cell).ToList();
            Assert.That(cleared, Has.Count.EqualTo(3));
            Assert.That(cleared.All(c => c.X == 1), Is.True);
        }

        [Test]
        public void TappedDisco_ClearsTheMostCommonColour()
        {
            var board = Board.FromRows(
                "0102",
                "1D03",
                "2304");
            var resolution = Resolve(board, Move.Tap(1, 1));
            var cleared = FirstClear(resolution).Cleared;
            Assert.That(cleared.Count(c => c.Item is DiscoItem), Is.EqualTo(1));
            Assert.That(cleared.Where(c => c.Item is CubeItem).All(c => c.Item.Color == 0), Is.True);
            Assert.That(cleared.Count(c => c.Item is CubeItem), Is.EqualTo(4));
        }

        [Test]
        public void Tap_CostsOneMoveAndRecordsNoSwap()
        {
            var session = new GameSession(TestLevels.Score(moves: 10, target: 100000), new ScoringRules(), 7UL);
            session.Board.Set(3, 3, ItemFactory.FromSymbol('B'));
            var resolution = session.Apply(Move.Tap(3, 3));
            Assert.That(session.MovesLeft, Is.EqualTo(9));
            Assert.That(session.MovesUsed, Is.EqualTo(1));
            Assert.That(resolution.Steps.OfType<SwapStep>(), Is.Empty);
            Assert.That(resolution.SpecialsActivated, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void ValidMoves_IncludeATapForEverySpecial()
        {
            var board = Board.FromRows(
                "0123",
                "1B3H",
                "2301");
            var taps = MoveFinder.ValidMoves(board).Where(m => m.IsTap).ToList();
            Assert.That(taps, Is.EquivalentTo(new[] { Move.Tap(1, 1), Move.Tap(3, 1) }));
        }

        [Test]
        public void Tap_IsNotEqualToAnySwap()
        {
            Assert.That(Move.Tap(1, 1), Is.Not.EqualTo(new Move(1, 1, 2, 1)));
            Assert.That(Move.Tap(1, 1).Normalized(), Is.EqualTo(Move.Tap(1, 1)));
        }
    }
}
