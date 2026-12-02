using System.Globalization;

namespace Match3.Episodes.Runtime
{
    public static class EpisodeCsv
    {
        public const string Header = "level_id,designer_label,policy,episode,board_seed,won,moves_used,moves_left,move_limit,final_score,goal_progress,cascades,shuffles,specials_created";

        public static string Format(EpisodeRecord record)
        {
            var c = CultureInfo.InvariantCulture;
            return string.Join(",",
                record.LevelId,
                record.DesignerLabel,
                record.Policy,
                record.Episode.ToString(c),
                record.BoardSeed.ToString(c),
                record.Won ? "1" : "0",
                record.MovesUsed.ToString(c),
                record.MovesLeft.ToString(c),
                record.MoveLimit.ToString(c),
                record.FinalScore.ToString(c),
                record.GoalProgress.ToString("0.####", c),
                record.Cascades.ToString(c),
                record.Shuffles.ToString(c),
                record.SpecialsCreated.ToString(c));
        }
    }
}
