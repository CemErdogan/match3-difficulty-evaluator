using System.Linq;
using Match3.Boards.Runtime;
using Match3.Items.Runtime;
using Match3.Randomness.Runtime;
using Match3.Mechanics.Runtime;
using Match3.Sessions.Runtime;
using NUnit.Framework;

namespace Match3.Tests
{
    public class CascadeResolverTests
    {
        private const int Colors = 5;

        private static MoveResolution Resolve(Board board, Move move, int[] collected, ulong seed = 1UL)
        {
            var resolver = new CascadeResolver(SpawnTable.Uniform(Colors), new ScoringRules(), true);
            var resolution = new MoveResolution(move);
            board.Swap(move.From, move.To);
            resolver.Resolve(board, new Pcg32(seed), new RefillSequence(seed, board.Width), resolution, collected, 0);
            return resolution;
        }

        [Test]
        public void Resolve_ClearsMatchAndRefillsEveryCell()
        {
            var board = Board.FromRows(
                "1234",
                "2341",
                "0010");
            var collected = new int[Colors];
            var resolution = Resolve(board, new Move(2, 0, 3, 0), collected);
            Assert.That(collected[0], Is.GreaterThanOrEqualTo(3));
            Assert.That(board.PlayableCells().All(c => board.HasItem(c)), Is.True);
            Assert.That(MatchFinder.HasAnyMatch(board), Is.False);
            Assert.That(resolution.Cascades, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void Resolve_TilesFallIntoClearedCells()
        {
            var board = Board.FromRows(
                "4123",
                "3412",
                "0010");
            var collected = new int[Colors];
            var resolution = Resolve(board, new Move(2, 0, 3, 0), collected);
            var gravity = resolution.Steps.OfType<GravityStep>().First();
            Assert.That(gravity.Falls.Any(f => f.From == new CellPosition(0, 1) && f.To == new CellPosition(0, 0)), Is.True);
        }

        [Test]
        public void Resolve_CreatesRocketAtSwappedCell_ForRunOfFour()
        {
            var board = Board.FromRows(
                "12341",
                "23412",
                "00010");
            var collected = new int[Colors];
            var resolution = Resolve(board, new Move(4, 0, 3, 0), collected);
            var clear = resolution.Steps.OfType<ClearStep>().First();
            Assert.That(clear.Created, Has.Count.EqualTo(1));
            Assert.That(clear.Created[0].Item.Type, Is.EqualTo(ItemType.RocketHorizontal));
            Assert.That(clear.Created[0].Cell, Is.EqualTo(new CellPosition(3, 0)));
        }

        [Test]
        public void Resolve_CreatesDisco_ForStraightRunOfFive()
        {
            var board = Board.FromRows(
                "12341",
                "23041",
                "00100");
            var resolution = Resolve(board, new Move(2, 0, 2, 1), new int[Colors]);
            var created = resolution.Steps.OfType<ClearStep>().First().Created.Single();
            Assert.That(created.Item, Is.SameAs(ItemFactory.FromSymbol(DiscoItem.DiscoSymbol)));
            Assert.That(created.Cell, Is.EqualTo(new CellPosition(2, 0)));
        }

        [Test]
        public void Resolve_ActivatedRocketClearsWholeRow()
        {
            var board = Board.FromRows(
                "3021",
                "4H32",
                "0143");
            var collected = new int[Colors];
            var resolution = Resolve(board, new Move(1, 1, 0, 1), collected);
            var clear = resolution.Steps.OfType<ClearStep>().First();
            Assert.That(clear.Cleared.Count(t => t.Cell.Y == 1), Is.EqualTo(4));
            Assert.That(resolution.SpecialsActivated, Is.EqualTo(1));
        }

        [Test]
        public void Resolve_SpecialsChain()
        {
            var board = Board.FromRows(
                "3021",
                "4HV3",
                "0143");
            var collected = new int[Colors];
            var resolution = Resolve(board, new Move(1, 1, 0, 1), collected);
            var clear = resolution.Steps.OfType<ClearStep>().First();
            Assert.That(resolution.SpecialsActivated, Is.EqualTo(2));
            Assert.That(clear.Cleared.Count(t => t.Cell.X == 2), Is.EqualTo(3));
        }

        [Test]
        public void Resolve_ScoreCountsTilesAndSpecials()
        {
            var board = Board.FromRows(
                "1234",
                "2341",
                "0010");
            var collected = new int[Colors];
            var resolution = Resolve(board, new Move(2, 0, 3, 0), collected);
            var scoring = new ScoringRules();
            var expected = resolution.TilesCleared * scoring.pointsPerTile + resolution.SpecialsCreated * scoring.pointsPerSpecialCreated;
            Assert.That(resolution.ScoreGained, Is.EqualTo(expected));
        }

        [Test]
        public void Resolve_LeavesHolesUntouched()
        {
            var board = Board.FromRows(
                "12#4",
                "2341",
                "0010");
            var collected = new int[Colors];
            Resolve(board, new Move(2, 0, 3, 0), collected);
            Assert.That(board.IsPlayable(2, 2), Is.False);
            Assert.That(board.HasItem(2, 2), Is.False);
        }
    }
}
