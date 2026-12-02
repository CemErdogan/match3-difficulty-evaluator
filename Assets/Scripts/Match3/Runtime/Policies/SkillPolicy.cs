using System.Collections.Generic;
using System.Globalization;
using Match3.Boards.Runtime;
using Match3.Episodes.Runtime;
using Match3.Randomness.Runtime;
using Match3.Sessions.Runtime;

namespace Match3.Policies.Runtime
{
    public sealed class SkillPolicy : IPolicy
    {
        public const string NamePrefix = "skill-";
        public const string NameFormat = "0.00";
        private const ulong CoinStream = 0xC0FFEEUL;

        private readonly double _skill;
        private readonly Pcg32 _coin;
        private readonly IPolicy _novice;
        private readonly IPolicy _expert;

        public SkillPolicy(double skill, ulong boardSeed)
        {
            _skill = skill;
            _coin = new Pcg32(SeedSchedule.PolicySeed(PolicyNames.Skill, boardSeed), CoinStream);
            _novice = HeuristicPolicies.Create(PolicyNames.Random, boardSeed);
            _expert = HeuristicPolicies.Create(PolicyNames.Lookahead, boardSeed);
            Name = NameFor(skill);
        }

        public string Name { get; }

        public static string NameFor(double skill)
        {
            return NamePrefix + skill.ToString(NameFormat, CultureInfo.InvariantCulture);
        }

        public Move Choose(GameSession session)
        {
            return Choose(session, session.ValidMoves);
        }

        public Move Choose(GameSession session, IReadOnlyList<Move> moves)
        {
            return _coin.NextDouble() < _skill ? _expert.Choose(session, moves) : _novice.Choose(session, moves);
        }
    }
}
