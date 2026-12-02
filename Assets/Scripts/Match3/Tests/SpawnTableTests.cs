using System.Linq;
using Match3.Levels.Runtime;
using Match3.Mechanics.Runtime;
using NUnit.Framework;

namespace Match3.Tests
{
    public class SpawnTableTests
    {
        private const int Draws = 2000;

        [Test]
        public void Uniform_CoversEveryColourEvenly()
        {
            var table = SpawnTable.Uniform(5);
            var refill = new RefillSequence(9UL, 1);
            var counts = new int[5];
            for (var i = 0; i < Draws; i++)
            {
                counts[table.Pick(refill.Next(0))]++;
            }

            Assert.That(counts.Min(), Is.GreaterThan(Draws / 5 * 0.85));
        }

        [Test]
        public void ColumnStreams_DoNotDependOnTheOrderColumnsAreDrawn()
        {
            var a = new RefillSequence(77UL, 3);
            var b = new RefillSequence(77UL, 3);
            var firstA = new[] { a.Next(0), a.Next(0), a.Next(2), a.Next(1), a.Next(2) };
            var secondB = new[] { b.Next(2), b.Next(1), b.Next(0), b.Next(2), b.Next(0) };
            Assert.That(secondB[2], Is.EqualTo(firstA[0]));
            Assert.That(secondB[4], Is.EqualTo(firstA[1]));
            Assert.That(secondB[0], Is.EqualTo(firstA[2]));
            Assert.That(secondB[3], Is.EqualTo(firstA[4]));
            Assert.That(secondB[1], Is.EqualTo(firstA[3]));
        }

        [Test]
        public void Clone_KeepsCountersButDrawsFromItsOwnSeed()
        {
            var live = new RefillSequence(5UL, 2);
            live.Next(1);
            var clone = live.Clone(6UL);
            Assert.That(clone.Drawn(1), Is.EqualTo(1));
            Assert.That(clone.Next(1), Is.Not.EqualTo(live.Next(1)));
        }

        [Test]
        public void Weights_NeverDrawAZeroWeightColour_AndFollowTheRatio()
        {
            var level = TestLevels.Score(colors: 4);
            level.spawnWeights = new[] { 3, 0, 1, 0 };
            var table = SpawnTable.For(level);
            var refill = new RefillSequence(4UL, 1);
            var counts = new int[4];
            for (var i = 0; i < Draws; i++)
            {
                counts[table.Pick(refill.Next(0))]++;
            }

            Assert.That(counts[1] + counts[3], Is.Zero);
            Assert.That((double)counts[0] / Draws, Is.EqualTo(0.75).Within(0.04));
        }

        [TestCase(new[] { 1, 1, 1 })]
        [TestCase(new[] { 1, -1, 1, 1, 1 })]
        [TestCase(new[] { 0, 0, 0, 0, 0 })]
        public void Validate_RejectsBadWeights(int[] weights)
        {
            var level = TestLevels.Score(colors: 5);
            level.spawnWeights = weights;
            Assert.That(level.Validate().Any(error => error.Contains("spawnWeights")), Is.True);
        }

        [Test]
        public void Validate_AcceptsEmptyWeights()
        {
            Assert.That(TestLevels.Score().Validate(), Is.Empty);
        }
    }
}
