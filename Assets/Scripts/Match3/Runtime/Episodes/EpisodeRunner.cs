using Match3.Levels.Runtime;
using Match3.Policies.Runtime;
using Match3.Mechanics.Runtime;
using Match3.Sessions.Runtime;

namespace Match3.Episodes.Runtime
{
    public static class EpisodeRunner
    {
        public static EpisodeRecord Run(LevelData level, ScoringRules scoring, IPolicy policy, int episode)
        {
            var session = new GameSession(level, scoring, SeedSchedule.BoardSeed(level.id, episode), false);
            while (session.Status == SessionStatus.Playing)
            {
                session.Apply(policy.Choose(session));
            }

            return ToRecord(session, policy.Name, episode);
        }

        public static EpisodeRecord ToRecord(GameSession session, string policyName, int episode)
        {
            return new EpisodeRecord
            {
                LevelId = session.Level.id,
                DesignerLabel = session.Level.designerLabel.ToString().ToLowerInvariant(),
                Policy = policyName,
                Episode = episode,
                BoardSeed = session.Seed,
                Won = session.Status == SessionStatus.Won,
                MovesUsed = session.MovesUsed,
                MovesLeft = session.MovesLeft,
                MoveLimit = session.Level.moveLimit,
                FinalScore = session.Score,
                GoalProgress = session.GoalProgress,
                Cascades = session.TotalCascades,
                Shuffles = session.TotalShuffles,
                SpecialsCreated = session.TotalSpecialsCreated
            };
        }
    }
}
