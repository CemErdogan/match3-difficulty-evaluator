using Match3.Episodes.Runtime;
using Match3.Levels.Runtime;
using Match3.Policies.Runtime;
using Match3.Mechanics.Runtime;
using NUnit.Framework;

namespace Match3.Tests
{
    public class EpisodeTests
    {
        [Test]
        public void BoardSeed_IsStableAndDistinct()
        {
            Assert.That(SeedSchedule.BoardSeed("a", 1), Is.EqualTo(SeedSchedule.BoardSeed("a", 1)));
            Assert.That(SeedSchedule.BoardSeed("a", 1), Is.Not.EqualTo(SeedSchedule.BoardSeed("a", 2)));
            Assert.That(SeedSchedule.BoardSeed("a", 1), Is.Not.EqualTo(SeedSchedule.BoardSeed("b", 1)));
        }

        [Test]
        public void Run_IsReproducible()
        {
            var level = TestLevels.Score(moves: 10, target: 100000);
            var seed = SeedSchedule.BoardSeed(level.id, 3);
            var a = EpisodeRunner.Run(level, new ScoringRules(), HeuristicPolicies.Create(PolicyNames.Greedy, seed), 3);
            var b = EpisodeRunner.Run(level, new ScoringRules(), HeuristicPolicies.Create(PolicyNames.Greedy, seed), 3);
            Assert.That(EpisodeCsv.Format(a), Is.EqualTo(EpisodeCsv.Format(b)));
        }

        [Test]
        public void Csv_HasOneValuePerHeaderColumn()
        {
            var level = TestLevels.Score(moves: 3);
            var record = EpisodeRunner.Run(level, new ScoringRules(), new RandomPolicy(1UL), 0);
            Assert.That(EpisodeCsv.Format(record).Split(',').Length, Is.EqualTo(EpisodeCsv.Header.Split(',').Length));
        }

        [Test]
        public void Mask_ProducesHolesFromTopRow()
        {
            var level = new LevelData { width = 4, height = 4, mask = new[] { "#...", "....", "....", "...#" } };
            Assert.That(level.HoleIndices(), Is.EquivalentTo(new[] { 12, 3 }));
        }

        [Test]
        public void Wilson_MatchesReferenceValues()
        {
            var (low, high) = WilsonInterval.Of(147, 500);
            Assert.That(low, Is.EqualTo(0.25576).Within(1e-4));
            Assert.That(high, Is.EqualTo(0.33538).Within(1e-4));
            Assert.That(WilsonInterval.Of(0, 0), Is.EqualTo((0.0, 1.0)));
        }

        [Test]
        public void Bands_FollowTheLadderRule()
        {
            Assert.That(DifficultyBands.Estimate(new[] { 0.6, 0.9, 1.0 }), Is.EqualTo(DifficultyLabel.Easy));
            Assert.That(DifficultyBands.Estimate(new[] { 0.2, 0.5, 0.9 }), Is.EqualTo(DifficultyLabel.Medium));
            Assert.That(DifficultyBands.Estimate(new[] { 0.0, 0.3, 0.6 }), Is.EqualTo(DifficultyLabel.Hard));
        }
    }
}
