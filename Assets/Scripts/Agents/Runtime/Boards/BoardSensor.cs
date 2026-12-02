using System.Collections.Generic;
using Match3.Boards.Runtime;
using Match3.Items.Runtime;
using Match3.Levels.Runtime;
using Match3.Mechanics.Runtime;
using Match3.Policies.Runtime;
using Match3.Sessions.Runtime;
using Unity.MLAgents.Sensors;
using UnityEngine;

namespace Agents.Boards.Runtime
{
    public sealed class BoardSensor : ISensor
    {
        public const int PlayableChannel = LevelLimits.MaxColors + LevelLimits.SpecialItemTypeCount;
        public const int PreviewRightChannel = PlayableChannel + 1;
        public const int PreviewUpChannel = PreviewRightChannel + 1;
        public const int SpecialRightChannel = PreviewUpChannel + 1;
        public const int SpecialUpChannel = SpecialRightChannel + 1;
        public const int ChannelCount = SpecialUpChannel + 1;
        private const int ChannelsPerImage = 3;
        private const int ImageCount = (ChannelCount + ChannelsPerImage - 1) / ChannelsPerImage;
        private const byte On = 255;

        private readonly SessionBoard _board;
        private readonly string _name;
        private readonly ObservationSpec _spec;
        private readonly float[] _values = new float[ChannelCount * LevelLimits.MaxRows * LevelLimits.MaxColumns];
        private readonly Color32[] _pixels = new Color32[LevelLimits.MaxRows * LevelLimits.MaxColumns];
        private readonly List<byte> _compressed = new();
        private Texture2D _texture;

        public BoardSensor(SessionBoard board, string name)
        {
            _board = board;
            _name = name;
            _spec = ObservationSpec.Visual(ChannelCount, LevelLimits.MaxRows, LevelLimits.MaxColumns);
        }

        public ObservationSpec GetObservationSpec()
        {
            return _spec;
        }

        public int Write(ObservationWriter writer)
        {
            Fill();
            for (var channel = 0; channel < ChannelCount; channel++)
            {
                for (var row = 0; row < LevelLimits.MaxRows; row++)
                {
                    for (var column = 0; column < LevelLimits.MaxColumns; column++)
                    {
                        writer[channel, row, column] = _values[Index(channel, row, column)];
                    }
                }
            }

            return _values.Length;
        }

        public byte[] GetCompressedObservation()
        {
            Fill();
            if (_texture == null)
            {
                _texture = new Texture2D(LevelLimits.MaxColumns, LevelLimits.MaxRows, TextureFormat.RGB24, false);
            }

            _compressed.Clear();
            for (var image = 0; image < ImageCount; image++)
            {
                var pixel = 0;
                for (var row = LevelLimits.MaxRows - 1; row >= 0; row--)
                {
                    for (var column = 0; column < LevelLimits.MaxColumns; column++)
                    {
                        _pixels[pixel++] = new Color32(
                            Channel(image * ChannelsPerImage, row, column),
                            Channel(image * ChannelsPerImage + 1, row, column),
                            Channel(image * ChannelsPerImage + 2, row, column),
                            On);
                    }
                }

                _texture.SetPixels32(_pixels);
                _compressed.AddRange(_texture.EncodeToPNG());
            }

            return _compressed.ToArray();
        }

        public void Update()
        {
        }

        public void Reset()
        {
        }

        public CompressionSpec GetCompressionSpec()
        {
            var mapping = new int[ImageCount * ChannelsPerImage];
            for (var i = 0; i < mapping.Length; i++)
            {
                mapping[i] = i < ChannelCount ? i : -1;
            }

            return new CompressionSpec(SensorCompressionType.PNG, mapping);
        }

        public string GetName()
        {
            return _name;
        }

        private void Fill()
        {
            System.Array.Clear(_values, 0, _values.Length);
            var session = _board.Session;
            if (session == null)
            {
                return;
            }

            var board = session.Board;
            var swapValues = session.Status == SessionStatus.Playing ? new SimulatedSwapValues(session) : null;
            for (var row = 0; row < board.Height; row++)
            {
                for (var column = 0; column < board.Width; column++)
                {
                    if (!board.IsPlayable(column, row))
                    {
                        continue;
                    }

                    var item = board.Get(column, row);
                    _values[Index(PlayableChannel, row, column)] = 1f;
                    if (item != null && item.Color != Item.NoColor)
                    {
                        _values[Index(item.Color, row, column)] = 1f;
                    }

                    if (item is DiscoItem)
                    {
                        for (var special = 0; special < LevelLimits.SpecialItemTypeCount; special++)
                        {
                            _values[Index(LevelLimits.MaxColors + special, row, column)] = 1f;
                        }
                    }
                    else if (item != null && item.IsSpecial)
                    {
                        _values[Index(LevelLimits.MaxColors + (int)item.Type - 1, row, column)] = 1f;
                    }

                    WritePreview(session, swapValues, new CellPosition(column, row), new CellPosition(column + 1, row), PreviewRightChannel, SpecialRightChannel);
                    WritePreview(session, swapValues, new CellPosition(column, row), new CellPosition(column, row + 1), PreviewUpChannel, SpecialUpChannel);
                }
            }
        }

        private void WritePreview(GameSession session, SimulatedSwapValues swapValues, CellPosition from, CellPosition to, int valueChannel, int specialChannel)
        {
            if (swapValues == null || !session.Board.IsPlayable(to))
            {
                return;
            }

            var move = new Move(from, to);
            _values[Index(valueChannel, from.Y, from.X)] = swapValues.ValueOf(move);
            var outcome = SwapPreview.Evaluate(session.Board, move);
            _values[Index(specialChannel, from.Y, from.X)] = outcome.Matched > 0 && outcome.CreatesSpecial ? 1f : 0f;
        }

        private byte Channel(int channel, int row, int column)
        {
            return channel < ChannelCount ? (byte)System.Math.Round(_values[Index(channel, row, column)] * On) : (byte)0;
        }

        private static int Index(int channel, int row, int column)
        {
            return (channel * LevelLimits.MaxRows + row) * LevelLimits.MaxColumns + column;
        }
    }
}
