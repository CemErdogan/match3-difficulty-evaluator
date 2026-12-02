using System.Collections.Generic;
using System.Linq;
using Match3.Boards.Runtime;
using Match3.Items.Runtime;
using Match3.Levels.Runtime;
using Match3.Mechanics.Runtime;
using Match3.Policies.Runtime;
using Match3.Sessions.Runtime;
using NUnit.Framework;

namespace Match3.Tests
{
    public class PreviewPolicyTests
    {
        private const int Width = 8;
        private const int Height = 4;
        private const int Colors = 5;
        private const int Moves = 20;
        private const ulong Seed = 7UL;
        private const int GoalColor = 1;
        private const int GoalCount = 10;
        private const float Tolerance = 0.0001f;

        private static readonly string[] WeightedRows =
        {
            "13212301",
            "30334240",
            "12330131",
            "02402321"
        };

        private static readonly string[] TieRows =
        {
            "34343434",
            "00100000",
            "43034343",
            "00101123"
        };

        private static LevelData Level(GoalType goal)
        {
            return new LevelData
            {
                id = "preview",
                width = Width,
                height = Height,
                colorCount = Colors,
                moveLimit = Moves,
                goalType = goal,
                targetScore = 100000,
                collectTargets = new[] { new CollectTarget(GoalColor, GoalCount) }
            };
        }

        private static GameSession Session(GoalType goal, string[] rowsTopToBottom)
        {
            var session = new GameSession(Level(goal), new ScoringRules(), Seed);
            for (var row = 0; row < Height; row++)
            {
                var y = Height - 1 - row;
                for (var x = 0; x < Width; x++)
                {
                    session.Board.Set(x, y, ItemFactory.FromSymbol(rowsTopToBottom[row][x]));
                }
            }

            return session;
        }

        private static List<Move> Swaps(GameSession session)
        {
            return MoveFinder.ValidMoves(session.Board).Where(move => !move.IsTap).ToList();
        }

        private static float Preview(GameSession session, Move move)
        {
            var outcome = SwapPreview.Evaluate(session.Board, move);
            return outcome.Matched == 0 ? 0f : PreviewValue.Of(session, outcome);
        }

        [Test]
        public void PicksSwapWithHighestPreview()
        {
            var session = Session(GoalType.Score, WeightedRows);
            var swaps = Swaps(session);
            var best = swaps.Max(move => Preview(session, move));
            Assert.That(swaps.Count(move => Preview(session, move) == best), Is.EqualTo(1));
            var choice = new PreviewPolicy().Choose(session, swaps);
            Assert.That(choice, Is.EqualTo(swaps.First(move => Preview(session, move) == best)));
            Assert.That(choice, Is.EqualTo(new Move(1, 2, 1, 3)));
        }

        [Test]
        public void CollectLevel_PrefersGoalColourOverLargerOffGoalMatch()
        {
            var session = Session(GoalType.Collect, WeightedRows);
            var choice = new PreviewPolicy().Choose(session, Swaps(session));
            Assert.That(choice, Is.EqualTo(new Move(7, 2, 7, 3)));
            Assert.That(Preview(session, choice), Is.EqualTo(3f / PreviewValue.PreviewScale).Within(Tolerance));
            Assert.That(Preview(session, new Move(1, 2, 1, 3)), Is.EqualTo(4 * PreviewValue.OffGoalWeight / PreviewValue.PreviewScale).Within(Tolerance));
        }

        [Test]
        public void ValueIsCappedAtOne_SoLargerRawMatchesTieByOrder()
        {
            var session = Session(GoalType.Score, TieRows);
            var capped = new Move(2, 0, 3, 0);
            var larger = new Move(2, 1, 2, 2);
            var swaps = Swaps(session);
            Assert.That(SwapPreview.Evaluate(session.Board, capped).Matched, Is.EqualTo(6));
            Assert.That(SwapPreview.Evaluate(session.Board, larger).Matched, Is.EqualTo(8));
            Assert.That(Preview(session, capped), Is.EqualTo(1f));
            Assert.That(Preview(session, larger), Is.EqualTo(1f));
            Assert.That(new PreviewPolicy().Choose(session, swaps), Is.EqualTo(capped));
        }

        [Test]
        public void Ties_GoToRightwardSwapsBeforeUpwardThenLowerRowThenLowerColumn()
        {
            var session = Session(GoalType.Score, TieRows);
            var swaps = Swaps(session).Where(move => Preview(session, move) == 1f).ToList();
            Assert.That(swaps.Count, Is.GreaterThan(1));
            var expected = swaps
                .OrderBy(move => move.Normalized().To.X > move.Normalized().From.X ? 0 : 1)
                .ThenBy(move => move.Normalized().From.Y)
                .ThenBy(move => move.Normalized().From.X)
                .First();
            var reversed = swaps.AsEnumerable().Reverse().ToList();
            Assert.That(new PreviewPolicy().Choose(session, reversed), Is.EqualTo(expected));
            Assert.That(new PreviewPolicy().Choose(session, swaps), Is.EqualTo(expected));
        }

        [Test]
        public void UpwardTie_LosesToRightwardTie()
        {
            var session = Session(GoalType.Score, TieRows);
            var up = new Move(2, 1, 2, 2);
            var right = new Move(2, 0, 3, 0);
            Assert.That(new PreviewPolicy().Choose(session, new List<Move> { up, right }), Is.EqualTo(right));
            Assert.That(new PreviewPolicy().Choose(session, new List<Move> { right, up }), Is.EqualTo(right));
        }

        [Test]
        public void ChoosingAmongAllValidMoves_NeverReturnsTap()
        {
            var session = new GameSession(Level(GoalType.Score), new ScoringRules(), Seed);
            session.Board.Set(1, 1, ItemFactory.Rocket(true));
            session.Board.Set(5, 2, ItemFactory.Create(ItemType.Bomb, 0));
            var moves = MoveFinder.ValidMoves(session.Board);
            Assert.That(moves.Any(move => move.IsTap));
            Assert.That(new PreviewPolicy().Choose(session, moves).IsTap, Is.False);
        }

        [Test]
        public void SwapsWithOnlySpecials_FallBackToFirstSwapInOrder()
        {
            var session = new GameSession(Level(GoalType.Score), new ScoringRules(), Seed);
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    session.Board.Set(x, y, ItemFactory.Cube((x + 2 * y) % Colors));
                }
            }

            session.Board.Set(3, 1, ItemFactory.Rocket(true));
            session.Board.Set(6, 0, ItemFactory.Create(ItemType.Bomb, 0));
            var swaps = Swaps(session);
            Assert.That(swaps.All(move => Preview(session, move) == 0f));
            Assert.That(new PreviewPolicy().Choose(session, swaps), Is.EqualTo(swaps.OrderBy(move => move.Normalized().To.X > move.Normalized().From.X ? 0 : 1)
                .ThenBy(move => move.Normalized().From.Y).ThenBy(move => move.Normalized().From.X).First()));
        }

        [Test]
        public void IsDeterministicAndLeavesSessionUntouched()
        {
            var session = Session(GoalType.Score, WeightedRows);
            var swaps = Swaps(session);
            var before = session.Board.Clone();
            var first = new PreviewPolicy().Choose(session, swaps);
            var second = new PreviewPolicy().Choose(session, swaps);
            var repeated = new PreviewPolicy();
            Assert.That(second, Is.EqualTo(first));
            Assert.That(repeated.Choose(session, swaps), Is.EqualTo(repeated.Choose(session, swaps)));
            Assert.That(session.Board.SameItemsAs(before), Is.True);
        }

        [Test]
        public void IsCreatedByName_ButNotInDefaultSet()
        {
            Assert.That(HeuristicPolicies.Create(PolicyNames.Preview, Seed).Name, Is.EqualTo(PolicyNames.Preview));
            Assert.That(HeuristicPolicies.All, Does.Not.Contain(PolicyNames.Preview));
        }
    }
}
