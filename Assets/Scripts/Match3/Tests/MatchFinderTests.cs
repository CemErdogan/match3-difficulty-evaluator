using System.Linq;
using Match3.Boards.Runtime;
using Match3.Items.Runtime;
using Match3.Mechanics.Runtime;
using NUnit.Framework;

namespace Match3.Tests
{
    public class MatchFinderTests
    {
        [Test]
        public void FindGroups_ReturnsNothing_WhenNoRunOfThree()
        {
            var board = Board.FromRows(
                "0101",
                "1010",
                "2323");
            Assert.That(MatchFinder.FindGroups(board), Is.Empty);
        }

        [Test]
        public void FindGroups_FindsHorizontalRunOfThree()
        {
            var board = Board.FromRows(
                "1234",
                "0001");
            var groups = MatchFinder.FindGroups(board);
            Assert.That(groups, Has.Count.EqualTo(1));
            Assert.That(groups[0].Cells, Has.Count.EqualTo(3));
            Assert.That(groups[0].SpecialToCreate, Is.Null);
        }

        [Test]
        public void FindGroups_MergesLShape_IntoOneBombGroup()
        {
            var board = Board.FromRows(
                "0123",
                "0234",
                "0001");
            var groups = MatchFinder.FindGroups(board);
            Assert.That(groups, Has.Count.EqualTo(1));
            Assert.That(groups[0].Cells, Has.Count.EqualTo(5));
            Assert.That(groups[0].SpecialToCreate, Is.EqualTo(ItemType.Bomb));
        }

        [Test]
        public void FindGroups_RunOfFour_CreatesRocketAlongTheRun()
        {
            var horizontal = Board.FromRows("12345", "00001");
            var vertical = Board.FromRows("01", "02", "03", "04", "15");
            Assert.That(MatchFinder.FindGroups(horizontal)[0].SpecialToCreate, Is.EqualTo(ItemType.RocketHorizontal));
            Assert.That(MatchFinder.FindGroups(vertical)[0].SpecialToCreate, Is.EqualTo(ItemType.RocketVertical));
        }

        [Test]
        public void FindGroups_RunOfFive_CreatesDisco()
        {
            var board = Board.FromRows("123451", "000001");
            Assert.That(MatchFinder.FindGroups(board)[0].SpecialToCreate, Is.EqualTo(ItemType.Disco));
        }

        [Test]
        public void FindGroups_KeepsSeparateRunsOfSameColorApart()
        {
            var board = Board.FromRows(
                "000",
                "121",
                "000");
            Assert.That(MatchFinder.FindGroups(board), Has.Count.EqualTo(2));
        }

        [Test]
        public void FindGroups_HolesBreakRuns()
        {
            var board = Board.FromRows("00#00");
            Assert.That(MatchFinder.FindGroups(board), Is.Empty);
        }

        [TestCase("0H0")]
        [TestCase("0B0")]
        [TestCase("0D0")]
        public void FindGroups_SpecialsBreakColourRuns(string top)
        {
            var board = Board.FromRows(top, "123");
            Assert.That(MatchFinder.FindGroups(board), Is.Empty);
        }
    }
}
