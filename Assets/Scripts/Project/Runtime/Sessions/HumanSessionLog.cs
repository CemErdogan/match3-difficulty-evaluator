using System.IO;
using System.Linq;
using Match3.Episodes.Runtime;
using Match3.Sessions.Runtime;
using UnityEngine;

namespace Project.Sessions.Runtime
{
    public static class HumanSessionLog
    {
        public const string PolicyName = "human";
        private const string FileName = "human_sessions.csv";

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        public static void Append(GameSession session)
        {
            var exists = File.Exists(FilePath);
            var previous = exists ? File.ReadLines(FilePath).Count(line => line.StartsWith(session.Level.id + ",")) : 0;
            var record = EpisodeRunner.ToRecord(session, PolicyName, previous);
            using var writer = new StreamWriter(FilePath, true);
            if (!exists)
            {
                writer.WriteLine(EpisodeCsv.Header);
            }

            writer.WriteLine(EpisodeCsv.Format(record));
        }
    }
}
