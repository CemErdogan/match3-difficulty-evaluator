using System.Collections.Generic;
using System.Linq;
using Match3.Boards.Runtime;
using Match3.Items.Runtime;
using Match3.Mechanics.Runtime;
using Match3.Policies.Runtime;
using Match3.Randomness.Runtime;
using Match3.Sessions.Runtime;
using NUnit.Framework;

namespace Match3.Tests
{
    public class PolicyCandidateTests
    {
        private const double Skill = 0.5;
        private const int Seeds = 12;
        private const ulong FirstSeed = 300UL;

        private static readonly string[] Names = HeuristicPolicies.All;

        private static GameSession WithSpecials(ulong seed)
        {
            var session = new GameSession(TestLevels.Score(), new ScoringRules(), seed);
            session.Board.Set(1, 1, ItemFactory.Rocket(true));
            session.Board.Set(3, 2, ItemFactory.Rocket(false));
            session.Board.Set(5, 4, ItemFactory.Create(ItemType.Bomb, 0));
            session.Board.Set(6, 6, ItemFactory.Create(ItemType.Disco, 0));
            return session;
        }

        private static List<Move> Swaps(GameSession session)
        {
            return session.ValidMoves.Where(move => !move.IsTap).ToList();
        }

        private static IEnumerable<IPolicy> AllPolicies(ulong seed)
        {
            foreach (var name in Names)
            {
                yield return HeuristicPolicies.Create(name, seed);
            }

            yield return new SkillPolicy(Skill, seed);
        }

        [Test]
        public void ChooseAmongAllValidMoves_PlaysExactlyLikeChoose()
        {
            for (var seed = FirstSeed; seed < FirstSeed + Seeds; seed++)
            {
                var plain = AllPolicies(seed).ToList();
                var restricted = AllPolicies(seed).ToList();
                for (var p = 0; p < plain.Count; p++)
                {
                    var plainSession = WithSpecials(seed);
                    var restrictedSession = WithSpecials(seed);
                    while (plainSession.Status == SessionStatus.Playing)
                    {
                        var expected = plain[p].Choose(plainSession);
                        var actual = restricted[p].Choose(restrictedSession, restrictedSession.ValidMoves);
                        Assert.That(actual, Is.EqualTo(expected), $"{plain[p].Name} seed {seed}");
                        plainSession.Apply(expected);
                        restrictedSession.Apply(actual);
                    }

                    Assert.That(restrictedSession.Score, Is.EqualTo(plainSession.Score), $"{plain[p].Name} seed {seed}");
                }
            }
        }

        [Test]
        public void ChooseAmongSwaps_NeverReturnsTap()
        {
            for (var seed = FirstSeed; seed < FirstSeed + Seeds; seed++)
            {
                foreach (var policy in AllPolicies(seed))
                {
                    var session = WithSpecials(seed);
                    var swaps = Swaps(session);
                    var choice = policy.Choose(session, swaps);
                    Assert.That(choice.IsTap, Is.False, $"{policy.Name} seed {seed}");
                    Assert.That(swaps, Does.Contain(choice), $"{policy.Name} seed {seed}");
                    Assert.That(session.IsValid(choice), Is.True, $"{policy.Name} seed {seed}");
                }
            }
        }

        [Test]
        public void GreedyAmongSwaps_ReturnsHighestValueSwap_WhereUnrestrictedGreedyTaps()
        {
            var tapsSeen = 0;
            for (var seed = FirstSeed; seed < FirstSeed + Seeds; seed++)
            {
                var session = WithSpecials(seed);
                var unrestricted = new GreedyPolicy(seed).Choose(session);
                tapsSeen += unrestricted.IsTap ? 1 : 0;

                var swaps = Swaps(session);
                var choice = new GreedyPolicy(seed).Choose(session, swaps);
                var refillSeed = new Pcg32(seed).NextULong();
                var best = swaps.Max(swap => ValueOf(session, swap, refillSeed));
                Assert.That(ValueOf(session, choice, refillSeed), Is.EqualTo(best), $"seed {seed}");
            }

            Assert.That(tapsSeen, Is.GreaterThan(0));
        }

        private static double ValueOf(GameSession session, Move move, ulong refillSeed)
        {
            var clone = session.Clone(refillSeed);
            clone.Apply(move);
            return MoveValue.Of(session, clone);
        }
    }
}
