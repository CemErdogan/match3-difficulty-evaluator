using System;
using System.Collections.Generic;
using Match3.Boards.Runtime;
using Match3.Items.Runtime;
using Match3.Levels.Runtime;
using Match3.Randomness.Runtime;
using Match3.Mechanics.Runtime;

namespace Match3.Sessions.Runtime
{
    public sealed class GameSession
    {
        private readonly ScoringRules _scoring;
        private readonly SpawnTable _spawns;
        private readonly CascadeResolver _resolver;
        private readonly Pcg32 _random;
        private readonly RefillSequence _refill;
        private readonly int[] _collected;
        private List<Move> _validMoves;

        public GameSession(LevelData level, ScoringRules scoring, ulong seed, bool recordSteps = true)
        {
            var errors = level.Validate();
            if (errors.Count > 0)
            {
                throw new ArgumentException($"Level '{level.id}' is invalid: {string.Join("; ", errors)}");
            }

            Level = level;
            Seed = seed;
            _scoring = scoring;
            RecordsSteps = recordSteps;
            _random = new Pcg32(seed);
            _refill = new RefillSequence(seed, level.width);
            _spawns = SpawnTable.For(level);
            _resolver = new CascadeResolver(_spawns, scoring, recordSteps);
            _collected = new int[level.colorCount];
            Board = new Board(level.width, level.height, level.HoleIndices());
            foreach (var (index, layers) in level.Blockers())
            {
                Board.Set(index % level.width, index / level.width, ItemFactory.Blocker(layers));
            }

            BoardGenerator.Fill(Board, level.colorCount, _random);
            MovesLeft = level.moveLimit;
        }

        private GameSession(GameSession source, ulong seed, bool recordSteps)
        {
            Level = source.Level;
            Seed = seed;
            _scoring = source._scoring;
            RecordsSteps = recordSteps;
            _random = new Pcg32(seed);
            _refill = source._refill.Clone(seed);
            _spawns = source._spawns;
            _resolver = new CascadeResolver(_spawns, _scoring, recordSteps);
            _collected = (int[])source._collected.Clone();
            Board = source.Board.Clone();
            MovesLeft = source.MovesLeft;
            MovesUsed = source.MovesUsed;
            Score = source.Score;
            Status = source.Status;
            TotalCascades = source.TotalCascades;
            TotalShuffles = source.TotalShuffles;
            TotalSpecialsCreated = source.TotalSpecialsCreated;
        }

        public LevelData Level { get; }
        public ulong Seed { get; }
        private bool RecordsSteps { get; }
        public Board Board { get; }
        public int MovesLeft { get; private set; }
        public int MovesUsed { get; private set; }
        public int Score { get; private set; }
        public SessionStatus Status { get; private set; }
        public int TotalCascades { get; private set; }
        public int TotalShuffles { get; private set; }
        public int TotalSpecialsCreated { get; private set; }
        public IReadOnlyList<int> Collected => _collected;

        public IReadOnlyList<Move> ValidMoves => _validMoves ??= MoveFinder.ValidMoves(Board);

        public int GoalCount => Level.goalType == GoalType.Score ? 1 : Level.collectTargets.Length;

        public float GoalProgress
        {
            get
            {
                var total = 0f;
                for (var i = 0; i < GoalCount; i++)
                {
                    total += GoalProgressFor(i);
                }

                return total / GoalCount;
            }
        }

        public bool AllGoalsComplete
        {
            get
            {
                for (var i = 0; i < GoalCount; i++)
                {
                    if (!IsGoalComplete(i))
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        private bool IsGoalComplete(int goalIndex)
        {
            if (Level.goalType == GoalType.Score)
            {
                return Score >= Level.targetScore;
            }

            var target = Level.collectTargets[goalIndex];
            return _collected[target.color] >= target.count;
        }

        private float GoalProgressFor(int goalIndex)
        {
            if (Level.goalType == GoalType.Score)
            {
                return Math.Min(1f, (float)Score / Level.targetScore);
            }

            var target = Level.collectTargets[goalIndex];
            return Math.Min(1f, (float)_collected[target.color] / target.count);
        }

        public bool IsValid(Move move)
        {
            return Status == SessionStatus.Playing && MoveFinder.IsValid(Board, move);
        }

        public MoveResolution Apply(Move move)
        {
            if (Status != SessionStatus.Playing)
            {
                throw new InvalidOperationException("The session has already ended.");
            }

            if (!MoveFinder.IsValid(Board, move))
            {
                throw new InvalidOperationException($"Move {move} is not valid.");
            }

            var resolution = new MoveResolution(move);
            if (!move.IsTap)
            {
                if (RecordsSteps)
                {
                    resolution.Add(new SwapStep(move));
                }

                Board.Swap(move.From, move.To);
            }

            MovesLeft--;
            MovesUsed++;
            _resolver.Resolve(Board, _random, _refill, resolution, _collected, Score);
            _validMoves = null;

            Score += resolution.ScoreGained;
            TotalCascades += resolution.Cascades;
            TotalSpecialsCreated += resolution.SpecialsCreated;
            if (resolution.Shuffled)
            {
                TotalShuffles++;
            }

            if (AllGoalsComplete)
            {
                Status = SessionStatus.Won;
            }
            else if (MovesLeft <= 0)
            {
                Status = SessionStatus.Lost;
            }

            return resolution;
        }

        public GameSession Clone(ulong seed, bool recordSteps = false)
        {
            return new GameSession(this, seed, recordSteps);
        }
    }
}
