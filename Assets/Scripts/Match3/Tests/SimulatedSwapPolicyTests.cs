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
    public class SimulatedSwapPolicyTests
    {
        private const int Width = 8;
        private const int Height = 4;
        private const int Colors = 5;
        private const int Moves = 20;
        private const ulong Seed = 7UL;
        private const int FarTarget = 100000;
        private const int FollowUpMoves = 4;

        private static readonly string[] Rows =
        {
            "13212301",
            "30334240",
            "12330131",
            "02402321"
        };

        private static LevelData Level(int targetScore)
        {
            return new LevelData
            {
                id = "simulated",
                width = Width,
                height = Height,
                colorCount = Colors,
                moveLimit = Moves,
                goalType = GoalType.Score,
                targetScore = targetScore
            };
        }

        private static GameSession Session(int targetScore)
        {
            var session = new GameSession(Level(targetScore), new ScoringRules(), Seed);
            for (var row = 0; row < Height; row++)
            {
                var y = Height - 1 - row;
                for (var x = 0; x < Width; x++)
                {
                    session.Board.Set(x, y, ItemFactory.FromSymbol(Rows[row][x]));
                }
            }

            return session;
        }

        private static List<Move> Swaps(GameSession session)
        {
            return session.ValidMoves.Where(move => !move.IsTap).ToList();
        }

        private static GameSession CloneAfter(GameSession session, Move move)
        {
            var clone = session.Clone(SimulatedSwapValues.SeedBase + (ulong)session.MovesLeft);
            clone.Apply(move);
            return clone;
        }

        [Test]
        public void EveryValidSwapHasAtLeastOne_AndMaximumIs255()
        {
            var session = Session(FarTarget);
            var values = new SimulatedSwapValues(session);
            var swaps = Swaps(session);
            Assert.That(swaps.Count, Is.GreaterThan(1));
            Assert.That(swaps.All(move => values.ByteOf(move) >= SimulatedSwapValues.MinValidByte));
            Assert.That(swaps.Max(move => values.ByteOf(move)), Is.EqualTo(SimulatedSwapValues.MaxByte));
            Assert.That(swaps.Min(move => values.ByteOf(move)), Is.LessThan(SimulatedSwapValues.MaxByte));
            Assert.That(values.ValueOf(swaps[0]), Is.EqualTo(values.ByteOf(swaps[0]) / 255f));
        }

        [Test]
        public void NonSwapsHaveZero()
        {
            var session = Session(FarTarget);
            var values = new SimulatedSwapValues(session);
            Assert.That(values.ByteOf(Move.Tap(0, 0)), Is.EqualTo(0));
            var invalid = new[] { new Move(0, 0, 1, 0), new Move(0, 0, 0, 1) }.First(move => !session.ValidMoves.Contains(move));
            Assert.That(values.ByteOf(invalid), Is.EqualTo(0));
        }

        [Test]
        public void RepeatedCallsAgree_AndLiveSessionIsUntouched()
        {
            var touched = Session(FarTarget);
            var untouched = Session(FarTarget);
            var first = new SimulatedSwapValues(touched);
            var second = new SimulatedSwapValues(touched);
            foreach (var move in Swaps(touched))
            {
                Assert.That(second.ByteOf(move), Is.EqualTo(first.ByteOf(move)));
            }

            var move0 = Swaps(untouched)[0];
            touched.Apply(move0);
            untouched.Apply(move0);
            Assert.That(touched.Board.SameItemsAs(untouched.Board), Is.True);
            Assert.That(touched.Score, Is.EqualTo(untouched.Score));
            for (var i = 0; i < FollowUpMoves; i++)
            {
                var next = Swaps(untouched)[0];
                Assert.That(Swaps(touched)[0], Is.EqualTo(next));
                touched.Apply(next);
                untouched.Apply(next);
                Assert.That(touched.Board.SameItemsAs(untouched.Board), Is.True);
            }
        }

        [Test]
        public void TeacherPicksMaximumWithLowestIndexTieBreak()
        {
            var session = Session(FarTarget);
            var values = new SimulatedSwapValues(session);
            var swaps = Swaps(session);
            var top = swaps.Where(move => values.ByteOf(move) == SimulatedSwapValues.MaxByte).ToList();
            var expected = top.OrderBy(move => SwapOrder.Of(move)).First();
            var policy = new SimulatedSwapPolicy();
            Assert.That(policy.Choose(session), Is.EqualTo(expected));
            Assert.That(policy.Choose(session, swaps), Is.EqualTo(expected));
            Assert.That(policy.Choose(session, swaps.AsEnumerable().Reverse().ToList()), Is.EqualTo(expected));
        }

        [Test]
        public void NeverReturnsTapWhenSwapExists()
        {
            var session = Session(FarTarget);
            session.Board.Set(1, 1, ItemFactory.Rocket(true));
            var moves = MoveFinder.ValidMoves(session.Board);
            Assert.That(moves.Any(move => move.IsTap));
            Assert.That(new SimulatedSwapPolicy().Choose(session, moves).IsTap, Is.False);
        }

        [Test]
        public void OnlyTaps_ReturnsFirstCandidate()
        {
            var session = Session(FarTarget);
            var taps = new List<Move> { Move.Tap(2, 1), Move.Tap(0, 0) };
            Assert.That(new SimulatedSwapPolicy().Choose(session, taps), Is.EqualTo(taps[0]));
        }

        [Test]
        public void OutrightWinningSwapIsRankedFirst()
        {
            var probe = Session(FarTarget);
            var swaps = Swaps(probe);
            var scores = swaps.Select(move => CloneAfter(probe, move).Score).ToList();
            var target = scores.Max();
            Assert.That(scores.Count(score => score < target), Is.GreaterThan(0));
            var session = Session(target);
            var values = new SimulatedSwapValues(session);
            var choice = new SimulatedSwapPolicy().Choose(session);
            Assert.That(CloneAfter(session, choice).Status, Is.EqualTo(SessionStatus.Won));
            Assert.That(values.ByteOf(choice), Is.EqualTo(SimulatedSwapValues.MaxByte));
            foreach (var move in swaps.Where(move => CloneAfter(session, move).Status == SessionStatus.Won))
            {
                Assert.That(values.ByteOf(move), Is.EqualTo(SimulatedSwapValues.MaxByte));
            }
        }

        [Test]
        public void IsCreatedByName_ButNotInDefaultSet()
        {
            Assert.That(HeuristicPolicies.Create(PolicyNames.SimulatedSwap, Seed).Name, Is.EqualTo(PolicyNames.SimulatedSwap));
            Assert.That(HeuristicPolicies.All, Does.Not.Contain(PolicyNames.SimulatedSwap));
        }
    }
}
