using System.Collections.Generic;
using Match3.Boards.Runtime;

namespace Match3.Sessions.Runtime
{
    public sealed class MoveResolution
    {
        private readonly List<ResolutionStep> _steps = new();

        public MoveResolution(Move move)
        {
            Move = move;
        }

        public Move Move { get; }
        public IReadOnlyList<ResolutionStep> Steps => _steps;
        public int ScoreGained { get; internal set; }
        public int TilesCleared { get; internal set; }
        public int Cascades { get; internal set; }
        public int SpecialsCreated { get; internal set; }
        public int SpecialsActivated { get; internal set; }
        public bool Shuffled { get; internal set; }

        internal void Add(ResolutionStep step)
        {
            _steps.Add(step);
        }
    }
}
