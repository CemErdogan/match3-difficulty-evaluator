using System.Linq;
using Match3.Boards.Runtime;
using Match3.Items.Runtime;
using Match3.Mechanics.Runtime;
using Match3.Randomness.Runtime;
using Match3.Sessions.Runtime;
using NUnit.Framework;

namespace Match3.Tests
{
    public class BlockerTests
    {
        private const int Colors = 5;
        private const int Seeds = 300;

        private static MoveResolution Resolve(Board board, Move move, int[] collected)
        {
            var resolver = new CascadeResolver(SpawnTable.Uniform(Colors), new ScoringRules(), true);
            var resolution = new MoveResolution(move);
            board.Swap(move.From, move.To);
            resolver.Resolve(board, new Pcg32(1UL), new RefillSequence(1UL, board.Width), resolution, collected, 0);
            return resolution;
        }

        private static ClearStep FirstClear(MoveResolution resolution)
        {
            return resolution.Steps.OfType<ClearStep>().First();
        }

        [Test]
        public void IsValid_False_ForAnySwapWithABlocker()
        {
            var board = Board.FromRows("0X0", "1H1");
            Assert.That(MoveFinder.IsValid(board, new Move(0, 1, 1, 1)), Is.False);
            Assert.That(MoveFinder.IsValid(board, new Move(1, 0, 1, 1)), Is.False);
        }

        [Test]
        public void MatchNextToBlocker_ClearsIt_WithoutCollectingAColour()
        {
            var board = Board.FromRows(
                "3421",
                "2X34",
                "0010");
            var collected = new int[Colors];
            var resolution = Resolve(board, new Move(2, 0, 3, 0), collected);
            var clear = FirstClear(resolution);
            Assert.That(clear.Cleared.Count, Is.EqualTo(4));
            Assert.That(clear.Cleared.Any(t => t.Item is BlockerItem && t.Cell == new CellPosition(1, 1)), Is.True);
            Assert.That(collected[0], Is.GreaterThanOrEqualTo(3));
        }

        [Test]
        public void MatchNextToLayeredBlocker_RemovesOneLayer_AndLeavesItInPlace()
        {
            var board = Board.FromRows(
                "3421",
                "2Y34",
                "0010");
            var clear = FirstClear(Resolve(board, new Move(2, 0, 3, 0), new int[Colors]));
            var crate = new CellPosition(1, 1);
            Assert.That(clear.Cleared.Any(t => t.Cell == crate && t.Item == ItemFactory.Blocker(2)), Is.True);
            Assert.That(clear.Created.Any(t => t.Cell == crate && t.Item == ItemFactory.Blocker(1)), Is.True);
        }

        [Test]
        public void LayeredBlocker_LosesOneLayerPerPass_EvenWhenTwoMatchedCellsTouchIt()
        {
            var board = Board.FromRows(
                "0342",
                "0Z21",
                "1003",
                "0432");
            var clear = FirstClear(Resolve(board, new Move(0, 0, 0, 1), new int[Colors]));
            Assert.That(clear.Created.Single(t => t.Item is BlockerItem).Item, Is.SameAs(ItemFactory.Blocker(2)));
        }

        [TestCase('X', 1)]
        [TestCase('Y', 2)]
        [TestCase('Z', 3)]
        public void BlockerSymbols_RoundTrip(char symbol, int layers)
        {
            var item = (BlockerItem)ItemFactory.FromSymbol(symbol);
            Assert.That(item.Layers, Is.EqualTo(layers));
            Assert.That(item.Symbol, Is.EqualTo(symbol));
            Assert.That(ItemFactory.Blocker(layers), Is.SameAs(item));
        }

        [Test]
        public void Session_PlacesLayeredBlockersFromMask()
        {
            var level = TestLevels.Score(width: 6, height: 6);
            level.mask = new[] { "......", ".X..Y.", "......", "......", "..Z...", "......" };
            var board = new GameSession(level, new ScoringRules(), 3UL).Board;
            Assert.That(((BlockerItem)board.Get(1, 4)).Layers, Is.EqualTo(1));
            Assert.That(((BlockerItem)board.Get(4, 4)).Layers, Is.EqualTo(2));
            Assert.That(((BlockerItem)board.Get(2, 1)).Layers, Is.EqualTo(3));
        }

        [Test]
        public void Explosion_ClearsBlocker()
        {
            var board = Board.FromRows(
                "H234",
                "13X4");
            var resolution = Resolve(board, new Move(0, 1, 0, 0), new int[Colors]);
            Assert.That(FirstClear(resolution).Cleared.Any(t => t.Item is BlockerItem), Is.True);
        }

        [Test]
        public void Blocker_FallsIntoEmptyCellBelow()
        {
            var board = Board.FromRows("X", ".");
            FallAndFill.Apply(board, SpawnTable.Uniform(Colors), new RefillSequence(1UL, board.Width), null, null);
            Assert.That(board.Get(0, 0), Is.InstanceOf<BlockerItem>());
            Assert.That(board.Get(0, 1), Is.InstanceOf<CubeItem>());
        }

        [Test]
        public void Shuffle_KeepsBlockersInPlace()
        {
            var board = Board.FromRows(
                "0101",
                "1X10",
                "0101",
                "10X0");
            StuckResolver.Shuffle(board, 3, new Pcg32(5UL));
            Assert.That(board.Get(1, 2), Is.InstanceOf<BlockerItem>());
            Assert.That(board.Get(2, 0), Is.InstanceOf<BlockerItem>());
            Assert.That(board.PlayableCells().Count(cell => board.Get(cell) is BlockerItem), Is.EqualTo(2));
        }

        [TestCase(3)]
        [TestCase(6)]
        public void Session_PlacesBlockersFromMask_AndStillHasAValidMove(int colors)
        {
            var level = TestLevels.Score(width: 6, height: 6, colors: colors);
            level.mask = new[] { "......", ".X..X.", "XX..XX", "......", ".X..X.", "......" };
            for (var seed = 0UL; seed < Seeds; seed++)
            {
                var session = new GameSession(level, new ScoringRules(), seed);
                var board = session.Board;
                Assert.That(board.PlayableCells().Count(cell => board.Get(cell) is BlockerItem), Is.EqualTo(8), $"seed {seed}");
                Assert.That(board.Get(0, 3), Is.InstanceOf<BlockerItem>(), $"seed {seed}");
                Assert.That(MatchFinder.HasAnyMatch(board), Is.False, $"seed {seed}");
                Assert.That(MoveFinder.HasAnyValidMove(board), Is.True, $"seed {seed}");
            }
        }
    }
}
