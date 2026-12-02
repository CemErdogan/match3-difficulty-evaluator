using System;
using Match3.Episodes.Runtime;

namespace Match3.Policies.Runtime
{
    public static class HeuristicPolicies
    {
        public const int LookaheadSamples = 6;
        public const int LookaheadDepth = 3;

        public static readonly string[] All = { PolicyNames.Random, PolicyNames.Greedy, PolicyNames.Lookahead };

        public static IPolicy Create(string name, ulong boardSeed)
        {
            var seed = SeedSchedule.PolicySeed(name, boardSeed);
            switch (name)
            {
                case PolicyNames.Random:
                    return new RandomPolicy(seed);
                case PolicyNames.Greedy:
                    return new GreedyPolicy(seed);
                case PolicyNames.Lookahead:
                    return new LookaheadPolicy(seed, LookaheadSamples, LookaheadDepth);
                case PolicyNames.SimulatedSwap:
                    return new SimulatedSwapPolicy();
                case PolicyNames.Preview:
                    return new PreviewPolicy();
                default:
                    throw new ArgumentException($"Unknown heuristic policy '{name}'.");
            }
        }
    }
}
