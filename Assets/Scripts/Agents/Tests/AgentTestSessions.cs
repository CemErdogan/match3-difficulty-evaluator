using System.Collections.Generic;
using Match3.Items.Runtime;
using Match3.Levels.Runtime;
using Match3.Mechanics.Runtime;
using Match3.Sessions.Runtime;

namespace Agents.Tests
{
    public static class AgentTestSessions
    {
        private static readonly ulong[] Seeds = { 1UL, 7UL, 42UL };
        private static readonly int[] PlayedMoveCounts = { 0, 4 };

        public static IEnumerable<(string name, GameSession session)> All()
        {
            foreach (var (levelName, level) in Levels())
            {
                foreach (var seed in Seeds)
                {
                    foreach (var played in PlayedMoveCounts)
                    {
                        var session = Create(level, seed, played);
                        if (session.Status == SessionStatus.Playing)
                        {
                            yield return ($"{levelName} seed {seed} played {played}", session);
                        }
                    }
                }
            }

            var withSpecials = Create(MaskedLevel(), Seeds[0], 0);
            PlaceSpecials(withSpecials);
            yield return ("masked level with specials", withSpecials);
        }

        public static GameSession Create(LevelData level, ulong seed, int playedMoves = 0)
        {
            var session = new GameSession(level, new ScoringRules(), seed);
            for (var i = 0; i < playedMoves && session.Status == SessionStatus.Playing && session.ValidMoves.Count > 0; i++)
            {
                session.Apply(session.ValidMoves[0]);
            }

            return session;
        }

        public static IEnumerable<(string name, LevelData level)> Levels()
        {
            yield return ("square 8x8", Sized(8, 8, 5));
            yield return ("non-square 10x6", Sized(10, 6, 4));
            yield return ("tall 6x10", Sized(6, 10, 4));
            yield return ("small 4x4", Sized(4, 4, 3));
            yield return ("maximum size", Sized(LevelLimits.MaxColumns, LevelLimits.MaxRows, LevelLimits.MaxColors));
            yield return ("collect", CollectLevel());
            yield return ("masked", MaskedLevel());
        }

        public static LevelData Sized(int width, int height, int colors)
        {
            return new LevelData
            {
                id = "agents-test-score",
                width = width,
                height = height,
                colorCount = colors,
                moveLimit = 25,
                goalType = GoalType.Score,
                targetScore = 4000
            };
        }

        public static LevelData CollectLevel()
        {
            return new LevelData
            {
                id = "agents-test-collect",
                width = 8,
                height = 8,
                colorCount = 5,
                moveLimit = 30,
                goalType = GoalType.Collect,
                collectTargets = new[] { new CollectTarget(1, 12), new CollectTarget(3, 8) }
            };
        }

        public static LevelData MaskedLevel()
        {
            var level = Sized(8, 8, 5);
            level.id = "agents-test-masked";
            level.mask = new[]
            {
                "#......#",
                "........",
                "........",
                "....X...",
                "........",
                "..Y.....",
                "........",
                "........"
            };
            return level;
        }

        public static void PlaceSpecials(GameSession session)
        {
            session.Board.Set(1, 1, ItemFactory.Rocket(true));
            session.Board.Set(3, 2, ItemFactory.Rocket(false));
            session.Board.Set(5, 4, ItemFactory.Create(ItemType.Bomb, 0));
            session.Board.Set(6, 6, ItemFactory.Create(ItemType.Disco, 0));
        }
    }
}
