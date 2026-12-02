using Agents.Learning.Runtime;
using Match3.Levels.Runtime;
using NUnit.Framework;
using Unity.MLAgents.Sensors;

namespace Agents.Tests
{
    public class AgentObservationsTests
    {
        private const int ScoreFlagIndex = 2;
        private const int ProgressIndex = 3;
        private const int FirstTargetIndex = 4;
        private const int ValuesPerColor = 2;

        [Test]
        public void Size_IsSixteen()
        {
            Assert.That(AgentObservations.Size, Is.EqualTo(4 + 2 * LevelLimits.MaxColors));
        }

        [Test]
        public void FreshSession_WritesSizeValuesInUnitRange()
        {
            foreach (var (name, level) in AgentTestSessions.Levels())
            {
                var values = Observe(AgentTestSessions.Create(level, 9UL));
                Assert.That(values.Length, Is.EqualTo(AgentObservations.Size), name);
                Assert.That(level.moveLimit, Is.LessThanOrEqualTo(AgentObservations.MoveScale), name);
                for (var i = 0; i < values.Length; i++)
                {
                    Assert.That(values[i], Is.InRange(0f, 1f), $"{name} value {i}");
                }

                Assert.That(values[0], Is.EqualTo(1f), name);
                Assert.That(values[ProgressIndex], Is.EqualTo(1f), name);
            }
        }

        [Test]
        public void GoalFlagsAndTargets_FollowTheLevel()
        {
            var score = Observe(AgentTestSessions.Create(AgentTestSessions.Sized(8, 8, 5), 9UL));
            Assert.That(score[ScoreFlagIndex], Is.EqualTo(1f));
            for (var color = 0; color < LevelLimits.MaxColors; color++)
            {
                Assert.That(score[FirstTargetIndex + color * ValuesPerColor], Is.Zero);
            }

            var level = AgentTestSessions.CollectLevel();
            var collect = Observe(AgentTestSessions.Create(level, 9UL));
            Assert.That(collect[ScoreFlagIndex], Is.Zero);
            for (var color = 0; color < LevelLimits.MaxColors; color++)
            {
                var isTarget = false;
                foreach (var target in level.collectTargets)
                {
                    isTarget |= target.color == color;
                }

                Assert.That(collect[FirstTargetIndex + color * ValuesPerColor], Is.EqualTo(isTarget ? 1f : 0f), $"colour {color}");
            }
        }

        [Test]
        public void PlayedSession_StaysInUnitRange()
        {
            foreach (var (name, level) in AgentTestSessions.Levels())
            {
                var values = Observe(AgentTestSessions.Create(level, 9UL, 6));
                for (var i = 0; i < values.Length; i++)
                {
                    Assert.That(values[i], Is.InRange(0f, 1f), $"{name} value {i}");
                }
            }
        }

        private static float[] Observe(Match3.Sessions.Runtime.GameSession session)
        {
            var sensor = new VectorSensor(AgentObservations.Size);
            AgentObservations.Write(sensor, session);
            return SensorSnapshot.WriteVector(sensor);
        }
    }
}
