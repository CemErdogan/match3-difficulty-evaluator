using Match3.Randomness.Runtime;
using NUnit.Framework;

namespace Match3.Tests
{
    public class Pcg32Tests
    {
        [Test]
        public void NextUInt_MatchesReferenceVector_ForSeed42Stream54()
        {
            var random = new Pcg32(42UL, 54UL);
            var expected = new uint[] { 0xa15c02b7, 0x7b47f409, 0xba1d3330, 0x83d2f293, 0xbfa4784b, 0xcbed606e };
            foreach (var value in expected)
            {
                Assert.That(random.NextUInt(), Is.EqualTo(value));
            }
        }

        [Test]
        public void NextInt_StaysInRange()
        {
            var random = new Pcg32(7UL);
            for (var i = 0; i < 10000; i++)
            {
                var value = random.NextInt(6);
                Assert.That(value, Is.InRange(0, 5));
            }
        }

        [Test]
        public void Clone_ContinuesTheSameSequence()
        {
            var random = new Pcg32(99UL);
            random.NextUInt();
            var clone = random.Clone();
            for (var i = 0; i < 100; i++)
            {
                Assert.That(clone.NextUInt(), Is.EqualTo(random.NextUInt()));
            }
        }
    }
}
