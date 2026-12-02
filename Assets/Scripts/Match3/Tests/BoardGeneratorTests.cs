using System.Linq;
using Match3.Boards.Runtime;
using Match3.Items.Runtime;
using Match3.Mechanics.Runtime;
using Match3.Randomness.Runtime;
using NUnit.Framework;

namespace Match3.Tests
{
    public class BoardGeneratorTests
    {
        private const int Seeds = 300;

        private static Board HoledBoard()
        {
            return new Board(7, 6, new[] { 0, 6, 17, 24, 35, 41 });
        }

        [TestCase(3)]
        [TestCase(4)]
        [TestCase(6)]
        public void Fill_HasNoMatchAndAValidMove(int colors)
        {
            for (var seed = 0UL; seed < Seeds; seed++)
            {
                var board = HoledBoard();
                BoardGenerator.Fill(board, colors, new Pcg32(seed));
                Assert.That(MatchFinder.HasAnyMatch(board), Is.False, $"seed {seed}");
                Assert.That(MoveFinder.HasAnyValidMove(board), Is.True, $"seed {seed}");
            }
        }

        [TestCase(3)]
        [TestCase(4)]
        [TestCase(6)]
        public void Shuffle_OfAnyCubeBoard_HasNoMatchAndAValidMove(int colors)
        {
            for (var seed = 0UL; seed < Seeds; seed++)
            {
                var random = new Pcg32(seed);
                var board = HoledBoard();
                foreach (var cell in board.PlayableCells())
                {
                    board.Set(cell, ItemFactory.Cube(random.NextInt(colors)));
                }

                StuckResolver.Shuffle(board, colors, random);
                Assert.That(MatchFinder.HasAnyMatch(board), Is.False, $"seed {seed}");
                Assert.That(MoveFinder.HasAnyValidMove(board), Is.True, $"seed {seed}");
            }
        }

        [Test]
        public void Shuffle_KeepsSpecialsInPlace()
        {
            var board = Board.FromRows(
                "0101",
                "1B10",
                "0101",
                "1010");
            StuckResolver.Shuffle(board, 3, new Pcg32(5UL));
            Assert.That(board.Get(1, 2).Type, Is.EqualTo(ItemType.Bomb));
            Assert.That(board.PlayableCells().Count(cell => board.Get(cell).IsSpecial), Is.EqualTo(1));
        }
    }
}
