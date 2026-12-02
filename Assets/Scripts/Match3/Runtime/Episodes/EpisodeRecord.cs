namespace Match3.Episodes.Runtime
{
    public sealed class EpisodeRecord
    {
        public string LevelId;
        public string DesignerLabel;
        public string Policy;
        public int Episode;
        public ulong BoardSeed;
        public bool Won;
        public int MovesUsed;
        public int MovesLeft;
        public int MoveLimit;
        public int FinalScore;
        public double GoalProgress;
        public int Cascades;
        public int Shuffles;
        public int SpecialsCreated;
    }
}
