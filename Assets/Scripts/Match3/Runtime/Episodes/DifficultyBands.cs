using System.Collections.Generic;
using Match3.Levels.Runtime;

namespace Match3.Episodes.Runtime
{
    public static class DifficultyBands
    {
        public const double Threshold = 0.5;

        public static DifficultyLabel Estimate(IReadOnlyList<double> ladderWinRates)
        {
            if (ladderWinRates[0] >= Threshold)
            {
                return DifficultyLabel.Easy;
            }

            return ladderWinRates[ladderWinRates.Count / 2] >= Threshold ? DifficultyLabel.Medium : DifficultyLabel.Hard;
        }
    }
}
