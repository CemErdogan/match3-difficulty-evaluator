using Match3.Policies.Runtime;
using Match3.Mechanics.Runtime;
using Match3.Sessions.Runtime;
using NUnit.Framework;

namespace Match3.Tests
{
    public class PolicyTests
    {
        private static double MeanScore(System.Func<ulong, IPolicy> create, int episodes)
        {
            var level = TestLevels.Score(moves: 10, target: 1000000);
            var total = 0.0;
            for (var episode = 0; episode < episodes; episode++)
            {
                var session = new GameSession(level, new ScoringRules(), (ulong)episode, false);
                var policy = create((ulong)episode + 1000UL);
                while (session.Status == SessionStatus.Playing)
                {
                    session.Apply(policy.Choose(session));
                }

                total += session.Score;
            }

            return total / episodes;
        }

        [Test]
        public void Policies_OnlyChooseValidMoves()
        {
            var session = new GameSession(TestLevels.Score(), new ScoringRules(), 11UL);
            IPolicy[] policies = { new RandomPolicy(1UL), new GreedyPolicy(1UL), new LookaheadPolicy(1UL, 2, 2) };
            foreach (var policy in policies)
            {
                Assert.That(session.IsValid(policy.Choose(session)), Is.True, policy.Name);
            }
        }

        [Test]
        public void Policies_DoNotMutateSession()
        {
            var session = new GameSession(TestLevels.Score(), new ScoringRules(), 11UL);
            var before = session.Board.Clone();
            new LookaheadPolicy(1UL, 2, 3).Choose(session);
            new GreedyPolicy(1UL).Choose(session);
            Assert.That(session.Board.SameItemsAs(before), Is.True);
            Assert.That(session.MovesUsed, Is.Zero);
        }

        [Test]
        public void Greedy_BeatsRandom()
        {
            var random = MeanScore(seed => new RandomPolicy(seed), 40);
            var greedy = MeanScore(seed => new GreedyPolicy(seed), 40);
            Assert.That(greedy, Is.GreaterThan(random));
        }
    }
}
