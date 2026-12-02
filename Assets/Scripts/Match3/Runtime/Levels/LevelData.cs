using System;
using System.Collections.Generic;
using Match3.Items.Runtime;

namespace Match3.Levels.Runtime
{
    [Serializable]
    public class LevelData
    {
        public string id = "level";
        public string displayName = "Level";
        public DifficultyLabel designerLabel;
        public int width = 8;
        public int height = 8;
        public int colorCount = 5;
        public int moveLimit = 20;
        public GoalType goalType;
        public int targetScore = 5000;
        public CollectTarget[] collectTargets = Array.Empty<CollectTarget>();
        public string[] mask = Array.Empty<string>();
        public int[] spawnWeights = Array.Empty<int>();

        public List<string> Validate()
        {
            var errors = new List<string>();
            if (width < LevelLimits.MinSize || width > LevelLimits.MaxColumns)
            {
                errors.Add($"width must be in [{LevelLimits.MinSize},{LevelLimits.MaxColumns}]");
            }

            if (height < LevelLimits.MinSize || height > LevelLimits.MaxRows)
            {
                errors.Add($"height must be in [{LevelLimits.MinSize},{LevelLimits.MaxRows}]");
            }

            if (colorCount < LevelLimits.MinColors || colorCount > LevelLimits.MaxColors)
            {
                errors.Add($"colorCount must be in [{LevelLimits.MinColors},{LevelLimits.MaxColors}]");
            }

            if (moveLimit <= 0)
            {
                errors.Add("moveLimit must be positive");
            }

            if (goalType == GoalType.Score && targetScore <= 0)
            {
                errors.Add("targetScore must be positive");
            }

            if (goalType == GoalType.Collect)
            {
                if (collectTargets == null || collectTargets.Length == 0)
                {
                    errors.Add("collect goal needs at least one target");
                }
                else
                {
                    foreach (var target in collectTargets)
                    {
                        if (target.color < 0 || target.color >= colorCount || target.count <= 0)
                        {
                            errors.Add($"invalid collect target (color {target.color}, count {target.count})");
                        }
                    }
                }
            }

            if (spawnWeights != null && spawnWeights.Length > 0)
            {
                var total = 0;
                var negative = false;
                foreach (var weight in spawnWeights)
                {
                    total += weight;
                    negative |= weight < 0;
                }

                if (spawnWeights.Length != colorCount || negative || total <= 0)
                {
                    errors.Add("spawnWeights needs one non-negative weight per colour and a positive total");
                }
            }

            if (mask != null && mask.Length > 0)
            {
                if (mask.Length != height)
                {
                    errors.Add("mask must have one row per board row");
                }

                foreach (var row in mask)
                {
                    if (row.Length != width)
                    {
                        errors.Add("every mask row must be as wide as the board");
                        break;
                    }
                }
            }

            return errors;
        }

        public List<int> HoleIndices()
        {
            return IndicesOf(LevelLimits.HoleSymbol);
        }

        public List<(int index, int layers)> Blockers()
        {
            var blockers = new List<(int index, int layers)>();
            ForEachMaskCell((index, symbol) =>
            {
                if (BlockerItem.TryLayers(symbol, out var layers))
                {
                    blockers.Add((index, layers));
                }
            });
            return blockers;
        }

        private List<int> IndicesOf(char symbol)
        {
            var indices = new List<int>();
            ForEachMaskCell((index, cell) =>
            {
                if (cell == symbol)
                {
                    indices.Add(index);
                }
            });
            return indices;
        }

        private void ForEachMaskCell(Action<int, char> visit)
        {
            if (mask == null || mask.Length == 0)
            {
                return;
            }

            for (var row = 0; row < mask.Length; row++)
            {
                var y = height - 1 - row;
                for (var x = 0; x < mask[row].Length; x++)
                {
                    visit(y * width + x, mask[row][x]);
                }
            }
        }
    }
}
