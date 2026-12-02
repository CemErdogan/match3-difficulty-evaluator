using Match3.Episodes.Runtime;
using Match3.Levels.Runtime;
using Match3.Mechanics.Runtime;
using Match3.Policies.Runtime;
using NUnit.Framework;

namespace Match3.Tests
{
    public class SkillPolicyTests
    {
        private const int Episodes = 6;

        [TestCase(0.0, PolicyNames.Random)]
        [TestCase(1.0, PolicyNames.Lookahead)]
        public void Endpoints_PlayExactlyLikeTheLadderAgents(double skill, string ladderAgent)
        {
            var level = TestLevels.Collect(1, 25, 12);
            for (var episode = 0; episode < Episodes; episode++)
            {
                var seed = SeedSchedule.BoardSeed(level.id, episode);
                var skilled = EpisodeRunner.Run(level, new ScoringRules(), new SkillPolicy(skill, seed), episode);
                var ladder = EpisodeRunner.Run(level, new ScoringRules(), HeuristicPolicies.Create(ladderAgent, seed), episode);
                Assert.That(skilled.FinalScore, Is.EqualTo(ladder.FinalScore), $"episode {episode}");
                Assert.That(skilled.MovesUsed, Is.EqualTo(ladder.MovesUsed), $"episode {episode}");
            }
        }

        [Test]
        public void Name_CarriesTheSkillWithInvariantFormatting()
        {
            Assert.That(new SkillPolicy(0.3, 1UL).Name, Is.EqualTo("skill-0.30"));
        }
    }
}
