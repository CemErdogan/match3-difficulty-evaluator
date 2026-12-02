using Agents.Boards.Runtime;
using Match3.Items.Runtime;
using Match3.Levels.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Agents.Tests
{
    public class BoardSensorTests
    {
        private const int ExpectedChannels = 14;
        private const float Tolerance = 0.5f / 255f + 1e-6f;

        [Test]
        public void Spec_IsChannelsRowsColumns()
        {
            using var harness = new SessionBoardHarness(AgentTestSessions.Create(AgentTestSessions.Sized(6, 5, 4), 1UL));
            var shape = harness.Sensor.GetObservationSpec().Shape;
            Assert.That(BoardSensor.ChannelCount, Is.EqualTo(ExpectedChannels));
            Assert.That(shape.Length, Is.EqualTo(3));
            Assert.That(shape[0], Is.EqualTo(ExpectedChannels));
            Assert.That(shape[1], Is.EqualTo(LevelLimits.MaxRows));
            Assert.That(shape[2], Is.EqualTo(LevelLimits.MaxColumns));
        }

        [Test]
        public void ItemChannels_AreOneHotPerPlayableCell()
        {
            foreach (var (name, session) in AgentTestSessions.All())
            {
                using var harness = new SessionBoardHarness(session);
                var snapshot = SensorSnapshot.FromWriter(harness.Sensor);
                var board = session.Board;
                for (var row = 0; row < LevelLimits.MaxRows; row++)
                {
                    for (var column = 0; column < LevelLimits.MaxColumns; column++)
                    {
                        var label = $"{name} cell ({column},{row})";
                        if (!board.IsPlayable(column, row))
                        {
                            for (var channel = 0; channel < BoardSensor.ChannelCount; channel++)
                            {
                                Assert.That(snapshot[channel, row, column], Is.Zero, $"{label} channel {channel}");
                            }

                            continue;
                        }

                        var item = board.Get(column, row);
                        Assert.That(snapshot[BoardSensor.PlayableChannel, row, column], Is.EqualTo(1f), label);
                        for (var color = 0; color < LevelLimits.MaxColors; color++)
                        {
                            var expected = item != null && item.Color == color ? 1f : 0f;
                            Assert.That(snapshot[color, row, column], Is.EqualTo(expected), $"{label} colour {color}");
                        }

                        for (var special = 0; special < LevelLimits.SpecialItemTypeCount; special++)
                        {
                            var expected = item is DiscoItem || (item != null && item.IsSpecial && (int)item.Type - 1 == special) ? 1f : 0f;
                            Assert.That(snapshot[LevelLimits.MaxColors + special, row, column], Is.EqualTo(expected), $"{label} special {special}");
                        }
                    }
                }
            }
        }

        [Test]
        public void PngEncoding_MatchesWrittenValues()
        {
            foreach (var (name, session) in AgentTestSessions.All())
            {
                using var harness = new SessionBoardHarness(session);
                var written = SensorSnapshot.FromWriter(harness.Sensor);
                var decoded = SensorSnapshot.FromPng(harness.Sensor);
                for (var channel = 0; channel < BoardSensor.ChannelCount; channel++)
                {
                    for (var row = 0; row < LevelLimits.MaxRows; row++)
                    {
                        for (var column = 0; column < LevelLimits.MaxColumns; column++)
                        {
                            Assert.That(decoded[channel, row, column], Is.EqualTo(written[channel, row, column]).Within(Tolerance), $"{name} channel {channel} cell ({column},{row})");
                        }
                    }
                }
            }
        }

        [Test]
        public void CompressionSpec_MapsEveryChannel()
        {
            using var harness = new SessionBoardHarness(AgentTestSessions.Create(AgentTestSessions.Sized(6, 5, 4), 1UL));
            var mapping = harness.Sensor.GetCompressionSpec().SensorCompressionType;
            Assert.That(mapping, Is.EqualTo(Unity.MLAgents.Sensors.SensorCompressionType.PNG));
            var channels = harness.Sensor.GetCompressionSpec().CompressedChannelMapping;
            for (var channel = 0; channel < BoardSensor.ChannelCount; channel++)
            {
                Assert.That(channels[channel], Is.EqualTo(channel));
            }
        }

        [Test]
        public void SessionLessSensor_WritesZeros()
        {
            var host = new GameObject("NoSession");
            try
            {
                var board = host.AddComponent<SessionBoard>();
                var sensor = new BoardSensor(board, "NoSession");
                var snapshot = SensorSnapshot.FromWriter(sensor);
                Assert.That(snapshot[BoardSensor.PlayableChannel, 0, 0], Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
