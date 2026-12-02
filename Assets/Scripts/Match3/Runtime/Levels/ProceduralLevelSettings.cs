using System;

namespace Match3.Levels.Runtime
{
    [Serializable]
    public class ProceduralLevelSettings
    {
        public int minWidth = 5;
        public int maxWidth = 14;
        public int maxWideWidth = 20;
        public double wideChance = 0.1;
        public int minHeight = 5;
        public int maxHeight = 10;
        public int minColors = 4;
        public int maxColors = 6;
        public int minMoves = 8;
        public int maxMoves = 30;
        public double collectChance = 0.5;
        public int maxCollectTargets = 3;
        public double holeChance = 0.35;
        public double maxHoleFraction = 0.15;
        public double minPointsPerMove = 450;
        public double maxPointsPerMove = 2000;
        public double minTilesPerMove = 0.8;
        public double maxTilesPerMove = 3.6;
        public int referenceCells = 64;
    }
}
