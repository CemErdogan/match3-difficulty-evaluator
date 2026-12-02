using System;
using System.Collections.Generic;
using System.Reflection;
using Agents.Boards.Runtime;
using Match3.Levels.Runtime;
using Unity.MLAgents.Sensors;
using UnityEngine;

namespace Agents.Tests
{
    public sealed class SensorSnapshot
    {
        private const string SetTargetName = "SetTarget";
        private const int ChannelsPerImage = 3;
        private const int PngSignatureLength = 8;
        private const int PngChunkOverhead = 12;
        private const int PngTypeOffset = 4;
        private const int PngTypeLength = 4;
        private const string PngEndType = "IEND";
        private const int TextureStub = 2;
        private const float ByteMax = 255f;
        private const int ByteShift = 8;

        private readonly float[] _values;

        private SensorSnapshot(float[] values)
        {
            _values = values;
        }

        public float this[int channel, int row, int column]
        {
            get { return _values[(channel * LevelLimits.MaxRows + row) * LevelLimits.MaxColumns + column]; }
        }

        public static SensorSnapshot FromWriter(BoardSensor sensor)
        {
            var values = new float[BoardSensor.ChannelCount * LevelLimits.MaxRows * LevelLimits.MaxColumns];
            var writer = new ObservationWriter();
            InvokeSetTarget(writer, values, sensor.GetObservationSpec());
            var written = sensor.Write(writer);
            Assert(written == values.Length, $"Sensor reported {written} values, expected {values.Length}.");
            return new SensorSnapshot(values);
        }

        public static float[] WriteVector(VectorSensor sensor)
        {
            var values = new float[sensor.GetObservationSpec().Shape[0]];
            var writer = new ObservationWriter();
            InvokeSetTarget(writer, values, sensor.GetObservationSpec());
            sensor.Write(writer);
            return values;
        }

        public static SensorSnapshot FromPng(BoardSensor sensor)
        {
            var values = new float[BoardSensor.ChannelCount * LevelLimits.MaxRows * LevelLimits.MaxColumns];
            var images = SplitPngs(sensor.GetCompressedObservation());
            Assert(images.Count * ChannelsPerImage >= BoardSensor.ChannelCount, $"Only {images.Count} PNG images for {BoardSensor.ChannelCount} channels.");
            for (var image = 0; image < images.Count; image++)
            {
                var texture = new Texture2D(TextureStub, TextureStub, TextureFormat.RGB24, false);
                try
                {
                    Assert(texture.LoadImage(images[image]), "PNG could not be decoded.");
                    Assert(texture.width == LevelLimits.MaxColumns && texture.height == LevelLimits.MaxRows, $"PNG is {texture.width}x{texture.height}.");
                    var pixels = texture.GetPixels32();
                    for (var textureRow = 0; textureRow < texture.height; textureRow++)
                    {
                        var row = LevelLimits.MaxRows - 1 - textureRow;
                        for (var column = 0; column < texture.width; column++)
                        {
                            var pixel = pixels[textureRow * texture.width + column];
                            Store(values, image * ChannelsPerImage, row, column, pixel.r);
                            Store(values, image * ChannelsPerImage + 1, row, column, pixel.g);
                            Store(values, image * ChannelsPerImage + 2, row, column, pixel.b);
                        }
                    }
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(texture);
                }
            }

            return new SensorSnapshot(values);
        }

        private static void Store(float[] values, int channel, int row, int column, byte value)
        {
            if (channel < BoardSensor.ChannelCount)
            {
                values[(channel * LevelLimits.MaxRows + row) * LevelLimits.MaxColumns + column] = value / ByteMax;
            }
        }

        private static void InvokeSetTarget(ObservationWriter writer, float[] values, ObservationSpec spec)
        {
            var method = typeof(ObservationWriter).GetMethod(
                SetTargetName,
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                new[] { typeof(IList<float>), typeof(ObservationSpec), typeof(int) },
                null);
            Assert(method != null, "ObservationWriter.SetTarget(IList<float>, ObservationSpec, int) was not found.");
            method.Invoke(writer, new object[] { values, spec, 0 });
        }

        private static List<byte[]> SplitPngs(byte[] data)
        {
            var images = new List<byte[]>();
            var position = 0;
            while (position < data.Length)
            {
                var start = position;
                position += PngSignatureLength;
                while (true)
                {
                    var length = ReadInt(data, position);
                    var type = System.Text.Encoding.ASCII.GetString(data, position + PngTypeOffset, PngTypeLength);
                    position += PngChunkOverhead + length;
                    if (type == PngEndType)
                    {
                        break;
                    }
                }

                var image = new byte[position - start];
                Array.Copy(data, start, image, 0, image.Length);
                images.Add(image);
            }

            return images;
        }

        private static int ReadInt(byte[] data, int position)
        {
            var value = 0;
            for (var i = 0; i < PngTypeLength; i++)
            {
                value = (value << ByteShift) | data[position + i];
            }

            return value;
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                NUnit.Framework.Assert.Fail(message);
            }
        }
    }
}
