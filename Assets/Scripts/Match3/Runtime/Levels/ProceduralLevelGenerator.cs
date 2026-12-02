using System;
using System.Collections.Generic;
using System.Text;
using Match3.Randomness.Runtime;

namespace Match3.Levels.Runtime
{
    public sealed class ProceduralLevelGenerator
    {
        private const char OpenCellSymbol = '.';
        private const int MinCollectCount = 3;
        private const int MinTargetScore = 500;
        private const int ScoreRounding = 100;

        private readonly ProceduralLevelSettings _settings;

        public ProceduralLevelGenerator(ProceduralLevelSettings settings)
        {
            _settings = settings;
        }

        public LevelData Generate(Pcg32 random, string id)
        {
            var s = _settings;
            var width = random.NextDouble() < s.wideChance
                ? Range(random, s.maxWidth + 1, s.maxWideWidth)
                : Range(random, s.minWidth, s.maxWidth);
            var height = Range(random, s.minHeight, s.maxHeight);
            var level = new LevelData
            {
                id = id,
                displayName = id,
                width = width,
                height = height,
                colorCount = Range(random, s.minColors, s.maxColors),
                moveLimit = Range(random, s.minMoves, s.maxMoves)
            };

            if (random.NextDouble() < s.holeChance)
            {
                level.mask = SymmetricMask(random, width, height);
            }

            var sizeFactor = Math.Sqrt((double)width * height / s.referenceCells);
            if (random.NextDouble() < s.collectChance)
            {
                level.goalType = GoalType.Collect;
                var targetCount = Range(random, 1, s.maxCollectTargets);
                var colors = PickDistinct(random, level.colorCount, targetCount);
                level.collectTargets = new CollectTarget[targetCount];
                for (var i = 0; i < targetCount; i++)
                {
                    var perMove = Lerp(s.minTilesPerMove, s.maxTilesPerMove, random.NextDouble()) * sizeFactor / Math.Sqrt(targetCount);
                    level.collectTargets[i] = new CollectTarget(colors[i], Math.Max(MinCollectCount, (int)Math.Round(perMove * level.moveLimit)));
                }
            }
            else
            {
                level.goalType = GoalType.Score;
                var perMove = Lerp(s.minPointsPerMove, s.maxPointsPerMove, random.NextDouble()) * sizeFactor;
                level.targetScore = Math.Max(MinTargetScore, (int)Math.Round(perMove * level.moveLimit / ScoreRounding) * ScoreRounding);
            }

            return level;
        }

        private string[] SymmetricMask(Pcg32 random, int width, int height)
        {
            var holes = new HashSet<(int x, int y)>();
            var budget = (int)(width * height * _settings.maxHoleFraction * random.NextDouble());
            while (holes.Count < budget)
            {
                var x = random.NextInt((width + 1) / 2);
                var y = random.NextInt(height);
                holes.Add((x, y));
                holes.Add((width - 1 - x, y));
            }

            var rows = new string[height];
            var builder = new StringBuilder(width);
            for (var row = 0; row < height; row++)
            {
                builder.Clear();
                var y = height - 1 - row;
                for (var x = 0; x < width; x++)
                {
                    builder.Append(holes.Contains((x, y)) ? LevelLimits.HoleSymbol : OpenCellSymbol);
                }

                rows[row] = builder.ToString();
            }

            return rows;
        }

        private static int[] PickDistinct(Pcg32 random, int range, int count)
        {
            var pool = new List<int>(range);
            for (var i = 0; i < range; i++)
            {
                pool.Add(i);
            }

            var picked = new int[count];
            for (var i = 0; i < count; i++)
            {
                var index = random.NextInt(pool.Count);
                picked[i] = pool[index];
                pool.RemoveAt(index);
            }

            return picked;
        }

        private static int Range(Pcg32 random, int inclusiveMin, int inclusiveMax)
        {
            return inclusiveMin + random.NextInt(inclusiveMax - inclusiveMin + 1);
        }

        private static double Lerp(double a, double b, double t)
        {
            return a + (b - a) * t;
        }
    }
}
