using System.Linq;
using Match3.Boards.Runtime;
using Match3.Items.Runtime;
using Match3.Mechanics.Runtime;
using Match3.Randomness.Runtime;
using Match3.Sessions.Runtime;
using NUnit.Framework;

namespace Match3.Tests
{
    public class SpecialSwapTests
    {
        private const int Colors = 5;

        private static MoveResolution Resolve(Board board, Move move)
        {
            var resolver = new CascadeResolver(SpawnTable.Uniform(Colors), new ScoringRules(), true);
            var resolution = new MoveResolution(move);
            board.Swap(move.From, move.To);
            resolver.Resolve(board, new Pcg32(1UL), new RefillSequence(1UL, board.Width), resolution, new int[Colors], 0);
            return resolution;
        }

        private static int ClearedOnFirstCascade(MoveResolution resolution)
        {
            return resolution.Steps.OfType<ClearStep>().First().Cleared.Count;
        }

        private static Board BoardWithPair(string pair)
        {
            return Board.FromRows(
                "01234",
                "12340",
                "23" + pair + "1",
                "34012",
                "40123");
        }

        [Test]
        public void IsValid_True_ForSpecialNextToAnyCube()
        {
            var board = Board.FromRows("H0");
            Assert.That(MoveFinder.IsValid(board, new Move(0, 0, 1, 0)), Is.True);
        }

        [Test]
        public void RocketSwappedWithCube_FiresAtItsNewCell()
        {
            var board = Board.FromRows(
                "3021",
                "4H32",
                "0143");
            var resolution = Resolve(board, new Move(1, 1, 1, 0));
            var clear = resolution.Steps.OfType<ClearStep>().First();
            Assert.That(clear.Cleared.Count(t => t.Cell.Y == 0), Is.EqualTo(4));
            Assert.That(resolution.SpecialsActivated, Is.EqualTo(1));
        }

        [Test]
        public void RocketPlusRocket_ClearsRowAndColumn()
        {
            var resolution = Resolve(BoardWithPair("HV"), new Move(2, 2, 3, 2));
            Assert.That(ClearedOnFirstCascade(resolution), Is.EqualTo(9));
            Assert.That(resolution.SpecialsActivated, Is.EqualTo(2));
        }

        [Test]
        public void RocketPlusBomb_ClearsThreeRowsAndThreeColumns()
        {
            var resolution = Resolve(BoardWithPair("HB"), new Move(2, 2, 3, 2));
            Assert.That(ClearedOnFirstCascade(resolution), Is.EqualTo(21));
        }

        [Test]
        public void BombPlusBomb_ClearsFiveByFiveArea()
        {
            var resolution = Resolve(BoardWithPair("BB"), new Move(2, 2, 3, 2));
            Assert.That(ClearedOnFirstCascade(resolution), Is.EqualTo(20));
        }

        [Test]
        public void DiscoSwappedWithCube_ClearsEveryCubeOfThatColour()
        {
            var resolution = Resolve(BoardWithPair("D3"), new Move(2, 2, 3, 2));
            var cleared = resolution.Steps.OfType<ClearStep>().First().Cleared;
            Assert.That(cleared.Count(t => t.Item is CubeItem), Is.EqualTo(6));
            Assert.That(cleared.Where(t => t.Item is CubeItem).All(t => t.Item.Color == 3), Is.True);
            Assert.That(cleared.Count(t => t.Item is DiscoItem), Is.EqualTo(1));
        }

        [Test]
        public void DiscoPlusDisco_ClearsTheWholeBoard()
        {
            var resolution = Resolve(BoardWithPair("DD"), new Move(2, 2, 3, 2));
            Assert.That(ClearedOnFirstCascade(resolution), Is.EqualTo(25));
        }

        [TestCase("DH")]
        [TestCase("DV")]
        [TestCase("DB")]
        public void DiscoPlusSpecial_FiresOnEveryCubeOfTheMostCommonColour(string pair)
        {
            var board = BoardWithPair(pair);
            var common = DiscoItem.MostCommonColor(board);
            var targets = board.PlayableCells().Where(c => board.Get(c) is CubeItem cube && cube.Color == common).ToList();
            var resolution = Resolve(board, new Move(2, 2, 3, 2));
            var cleared = resolution.Steps.OfType<ClearStep>().First().Cleared.Select(t => t.Cell).ToList();
            Assert.That(targets, Is.SubsetOf(cleared));
            Assert.That(cleared.Count, Is.GreaterThan(targets.Count + 2));
        }

        [Test]
        public void DiscoHitByExplosion_ClearsTheMostCommonColour()
        {
            var board = Board.FromRows(
                "3021",
                "4HD2",
                "0143");
            var resolution = Resolve(board, new Move(1, 1, 0, 1));
            var cleared = resolution.Steps.OfType<ClearStep>().First().Cleared.Select(t => t.Cell).ToList();
            Assert.That(resolution.SpecialsActivated, Is.EqualTo(2));
            Assert.That(cleared, Does.Contain(new CellPosition(1, 2)));
            Assert.That(cleared, Does.Contain(new CellPosition(0, 0)));
            Assert.That(cleared.Count, Is.EqualTo(6));
        }

        [Test]
        public void ClearedSpecials_DoNotCountTowardCollectGoals()
        {
            var board = Board.FromRows(
                "3021",
                "4H32",
                "0143");
            var collected = new int[Colors];
            var resolver = new CascadeResolver(SpawnTable.Uniform(Colors), new ScoringRules(), true);
            var move = new Move(1, 1, 1, 0);
            var resolution = new MoveResolution(move);
            board.Swap(move.From, move.To);
            resolver.Resolve(board, new Pcg32(1UL), new RefillSequence(1UL, board.Width), resolution, collected, 0);
            var cubes = resolution.Steps.OfType<ClearStep>().SelectMany(s => s.Cleared).Count(t => t.Item is CubeItem);
            Assert.That(collected.Sum(), Is.EqualTo(cubes));
        }

        [Test]
        public void MostCommonColour_BreaksTiesTowardTheLowestColour()
        {
            var board = Board.FromRows("3311", "2200", "D4H4");
            Assert.That(DiscoItem.MostCommonColor(board), Is.EqualTo(0));
        }

        [TestCase('H', ItemType.RocketHorizontal)]
        [TestCase('V', ItemType.RocketVertical)]
        [TestCase('B', ItemType.Bomb)]
        [TestCase('D', ItemType.Disco)]
        public void SpecialSymbols_RoundTrip(char symbol, ItemType type)
        {
            var item = ItemFactory.FromSymbol(symbol);
            Assert.That(item.Type, Is.EqualTo(type));
            Assert.That(item.Symbol, Is.EqualTo(symbol));
            Assert.That(item.Color, Is.EqualTo(Item.NoColor));
        }
    }
}
