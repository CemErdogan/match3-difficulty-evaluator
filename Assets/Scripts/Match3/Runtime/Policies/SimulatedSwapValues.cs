using System;
using System.Collections.Generic;
using Match3.Boards.Runtime;
using Match3.Sessions.Runtime;

namespace Match3.Policies.Runtime
{
    public sealed class SimulatedSwapValues
    {
        public const ulong SeedBase = 0x5EEDC0DEUL;
        public const int MaxByte = 255;
        public const int MinValidByte = 1;

        private readonly Dictionary<Move, double> _scores = new Dictionary<Move, double>();
        private readonly Dictionary<Move, int> _bytes = new Dictionary<Move, int>();

        public SimulatedSwapValues(GameSession session)
        {
            var refillSeed = SeedBase + (ulong)session.MovesLeft;
            var best = double.NegativeInfinity;
            foreach (var move in session.ValidMoves)
            {
                if (move.IsTap)
                {
                    continue;
                }

                var clone = session.Clone(refillSeed);
                clone.Apply(move);
                var score = MoveValue.Of(session, clone);
                _scores[move.Normalized()] = score;
                best = Math.Max(best, score);
            }

            foreach (var pair in _scores)
            {
                _bytes[pair.Key] = ToByte(pair.Value, best);
            }
        }

        public IReadOnlyCollection<Move> Swaps => _bytes.Keys;

        public bool Contains(Move move)
        {
            return _bytes.ContainsKey(move.Normalized());
        }

        public int ByteOf(Move move)
        {
            return _bytes.TryGetValue(move.Normalized(), out var value) ? value : 0;
        }

        public float ValueOf(Move move)
        {
            return ByteOf(move) / (float)MaxByte;
        }

        public double ScoreOf(Move move)
        {
            return _scores.TryGetValue(move.Normalized(), out var value) ? value : double.NegativeInfinity;
        }

        private static int ToByte(double score, double best)
        {
            if (best <= 0.0)
            {
                return MaxByte;
            }

            var scaled = (int)Math.Round(Math.Max(score, 0.0) / best * MaxByte, MidpointRounding.AwayFromZero);
            return Math.Clamp(scaled, MinValidByte, MaxByte);
        }
    }
}
