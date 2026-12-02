using System.Text;
using Match3.Boards.Runtime;
using Match3.Randomness.Runtime;
using Match3.Levels.Runtime;
using Match3.Policies.Runtime;
using Match3.Mechanics.Runtime;
using Match3.Sessions.Runtime;
using NUnit.Framework;

namespace Match3.Tests
{
    public class GoldenReplayTests
    {
        private const ulong FnvOffset = 14695981039346656037UL;
        private const ulong FnvPrime = 1099511628211UL;

        [TestCase(11UL, 18034307611824899787UL)]
        [TestCase(12UL, 5651382767850503417UL)]
        [TestCase(13UL, 11235856980653887104UL)]
        public void ScoreLevel_ReplaysIdentically(ulong seed, ulong expected)
        {
            Assert.That(Replay(TestLevels.Score(moves: 25, target: 100000), seed), Is.EqualTo(expected));
        }

        [TestCase(21UL, 15974543714781120191UL)]
        [TestCase(22UL, 2447187530390736310UL)]
        public void HoledCollectLevel_ReplaysIdentically(ulong seed, ulong expected)
        {
            var level = TestLevels.Collect(2, 1000, 25);
            level.mask = new[] { "#......#", "........", "...##...", "........", "........", "...##...", "........", "#......#" };
            Assert.That(Replay(level, seed), Is.EqualTo(expected));
        }

        [TestCase(31UL, 14972673652242314534UL)]
        [TestCase(32UL, 11156675417039375549UL)]
        public void BlockerLevel_ReplaysIdentically(ulong seed, ulong expected)
        {
            var level = TestLevels.Collect(1, 1000, 25);
            level.mask = new[] { "........", "..X..X..", "........", ".XX..XX.", "........", "..X..X..", "........", "........" };
            Assert.That(Replay(level, seed), Is.EqualTo(expected));
        }

        [TestCase(PolicyNames.Greedy, 41UL, 14782519639434774772UL)]
        [TestCase(PolicyNames.Lookahead, 42UL, 9737433748175283236UL)]
        public void SimulatingPolicies_ReplayIdentically(string policy, ulong seed, ulong expected)
        {
            var level = TestLevels.Collect(2, 1000, 12);
            level.mask = new[] { "........", "..Y..X..", "........", ".X....Z.", "........", "........", "........", "........" };
            level.spawnWeights = new[] { 3, 2, 2, 2, 1 };
            Assert.That(Replay(level, seed, HeuristicPolicies.Create(policy, seed)), Is.EqualTo(expected));
        }

        [TestCase("D3", 51UL, 11866767033999616861UL)]
        [TestCase("DD", 52UL, 2247992813685883911UL)]
        [TestCase("DH", 53UL, 6742618843092704783UL)]
        [TestCase("DB", 54UL, 4784253164852167180UL)]
        public void DiscoSwaps_ResolveIdentically(string pair, ulong seed, ulong expected)
        {
            var board = Board.FromRows("01234", "12340", "23" + pair + "1", "34012", "40123");
            var move = new Move(2, 2, 3, 2);
            var resolution = new MoveResolution(move);
            board.Swap(move.From, move.To);
            new CascadeResolver(SpawnTable.Uniform(5), new ScoringRules(), true)
                .Resolve(board, new Pcg32(seed), new RefillSequence(seed, board.Width), resolution, new int[5], 0);
            var trace = new StringBuilder();
            foreach (var step in resolution.Steps)
            {
                if (step is ClearStep clear)
                {
                    foreach (var cleared in clear.Cleared)
                    {
                        trace.Append(cleared.Cell).Append(cleared.Item.Symbol);
                    }

                    trace.Append('\n');
                }
            }

            trace.Append(resolution.ScoreGained).Append(' ').Append(resolution.SpecialsActivated).Append('\n').Append(board);
            Assert.That(Hash(trace.ToString()), Is.EqualTo(expected));
        }

        private static ulong Replay(LevelData level, ulong seed)
        {
            return Replay(level, seed, new RandomPolicy(seed + 1));
        }

        private static ulong Replay(LevelData level, ulong seed, IPolicy policy)
        {
            var session = new GameSession(level, new ScoringRules(), seed);
            var trace = new StringBuilder(session.Board.ToString());
            while (session.Status == SessionStatus.Playing)
            {
                var resolution = session.Apply(policy.Choose(session));
                trace.Append(resolution.Move).Append(' ')
                    .Append(resolution.ScoreGained).Append(' ')
                    .Append(resolution.TilesCleared).Append(' ')
                    .Append(resolution.Cascades).Append(' ')
                    .Append(resolution.SpecialsCreated).Append(' ')
                    .Append(resolution.SpecialsActivated).Append(' ')
                    .Append(resolution.Shuffled).Append(' ')
                    .Append(resolution.Steps.Count).Append('\n')
                    .Append(session.Board);
            }

            return Hash(trace.ToString());
        }

        private static ulong Hash(string trace)
        {
            var hash = FnvOffset;
            foreach (var b in Encoding.UTF8.GetBytes(trace))
            {
                hash = (hash ^ b) * FnvPrime;
            }

            return hash;
        }
    }
}
