using System;
using Match3.Levels.Runtime;
using Match3.Mechanics.Runtime;
using Match3.Sessions.Runtime;
using NUnit.Framework;

namespace Match3.Tests
{
    public class GameSessionTests
    {
        private static void PlayFirstMoves(GameSession session, int count)
        {
            for (var i = 0; i < count && session.Status == SessionStatus.Playing; i++)
            {
                session.Apply(session.ValidMoves[0]);
            }
        }

        [Test]
        public void NewSession_HasNoMatchesAndAtLeastOneMove()
        {
            for (ulong seed = 0; seed < 200; seed++)
            {
                var session = new GameSession(TestLevels.Score(), new ScoringRules(), seed);
                Assert.That(MatchFinder.HasAnyMatch(session.Board), Is.False);
                Assert.That(session.ValidMoves, Is.Not.Empty);
            }
        }

        [Test]
        public void SameSeedAndMoves_ProduceSameBoard()
        {
            var a = new GameSession(TestLevels.Score(), new ScoringRules(), 1234UL);
            var b = new GameSession(TestLevels.Score(), new ScoringRules(), 1234UL);
            PlayFirstMoves(a, 10);
            PlayFirstMoves(b, 10);
            Assert.That(a.Board.SameItemsAs(b.Board), Is.True);
            Assert.That(a.Score, Is.EqualTo(b.Score));
        }

        [Test]
        public void DifferentSeeds_ProduceDifferentBoards()
        {
            var a = new GameSession(TestLevels.Score(), new ScoringRules(), 1UL);
            var b = new GameSession(TestLevels.Score(), new ScoringRules(), 2UL);
            Assert.That(a.Board.SameItemsAs(b.Board), Is.False);
        }

        [Test]
        public void Clone_DoesNotAffectOriginal()
        {
            var session = new GameSession(TestLevels.Score(), new ScoringRules(), 5UL);
            var before = session.Board.Clone();
            var clone = session.Clone(77UL);
            PlayFirstMoves(clone, 5);
            Assert.That(session.Board.SameItemsAs(before), Is.True);
            Assert.That(session.MovesUsed, Is.Zero);
        }

        [Test]
        public void Clone_RefillsFromItsOwnSeed_NotTheOriginalStream()
        {
            var session = new GameSession(TestLevels.Score(), new ScoringRules(), 5UL);
            var cloneA = session.Clone(1UL);
            var cloneB = session.Clone(2UL);
            var move = session.ValidMoves[0];
            cloneA.Apply(move);
            cloneB.Apply(move);
            session.Apply(move);
            var allEqual = cloneA.Board.SameItemsAs(session.Board) && cloneB.Board.SameItemsAs(session.Board);
            Assert.That(allEqual, Is.False);
        }

        [Test]
        public void Session_IsLost_WhenMovesRunOut()
        {
            var session = new GameSession(TestLevels.Score(moves: 3, target: 1000000), new ScoringRules(), 3UL);
            PlayFirstMoves(session, 3);
            Assert.That(session.Status, Is.EqualTo(SessionStatus.Lost));
            Assert.That(session.MovesLeft, Is.Zero);
        }

        [Test]
        public void Session_IsWon_WhenScoreTargetReached()
        {
            var session = new GameSession(TestLevels.Score(target: 300), new ScoringRules(), 3UL);
            session.Apply(session.ValidMoves[0]);
            Assert.That(session.Status, Is.EqualTo(SessionStatus.Won));
            Assert.That(session.GoalProgress, Is.EqualTo(1f));
        }

        [Test]
        public void CollectGoal_TracksOnlyTargetColor()
        {
            var session = new GameSession(TestLevels.Collect(color: 2, count: 1000), new ScoringRules(), 9UL);
            PlayFirstMoves(session, 5);
            var expected = Math.Min(1f, session.Collected[2] / 1000f);
            Assert.That(session.GoalProgress, Is.EqualTo(expected).Within(1e-6));
        }

        [Test]
        public void Apply_Throws_ForInvalidMoveOrEndedSession()
        {
            var session = new GameSession(TestLevels.Score(moves: 1, target: 1000000), new ScoringRules(), 4UL);
            session.Apply(session.ValidMoves[0]);
            Assert.Throws<InvalidOperationException>(() => session.Apply(new Boards.Runtime.Move(0, 0, 1, 0)));
        }

        [Test]
        public void Session_AlwaysHasMovesAfterResolving_OnSmallThreeColorBoards()
        {
            var level = TestLevels.Score(width: 5, height: 5, colors: 3, moves: 60, target: 1000000);
            for (ulong seed = 0; seed < 30; seed++)
            {
                var session = new GameSession(level, new ScoringRules(), seed, false);
                while (session.Status == SessionStatus.Playing)
                {
                    Assert.That(session.ValidMoves, Is.Not.Empty);
                    Assert.That(MatchFinder.HasAnyMatch(session.Board), Is.False);
                    session.Apply(session.ValidMoves[session.ValidMoves.Count / 2]);
                }
            }
        }

        [Test]
        public void InvalidLevel_IsRejected()
        {
            var level = TestLevels.Score();
            level.colorCount = 9;
            Assert.Throws<ArgumentException>(() => new GameSession(level, new ScoringRules(), 1UL));
        }

        [Test]
        public void HolesAreRespected()
        {
            var level = TestLevels.Score();
            level.mask = new[] { "........", "........", "........", "........", "........", "..#.....", ".#......", "#......." };
            var session = new GameSession(level, new ScoringRules(), 1UL);
            PlayFirstMoves(session, 5);
            Assert.That(session.Board.IsPlayable(0, 0), Is.False);
            Assert.That(session.Board.HasItem(1, 1), Is.False);
        }
    }
}
