namespace Evaluation.Estimates.Editor
{
    public sealed class PolicyEstimate
    {
        public string Policy;
        public int Episodes;
        public int Wins;
        public double MeanMovesLeftOnWin;
        public double Low;
        public double High;

        public double WinRate => Episodes == 0 ? 0.0 : (double)Wins / Episodes;
    }
}
