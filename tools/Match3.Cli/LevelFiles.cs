using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Match3.Levels.Runtime;

namespace Match3.Cli
{
    public static class LevelFiles
    {
        private static readonly JsonSerializerOptions Options = new() { IncludeFields = true, PropertyNameCaseInsensitive = true };

        public static List<LevelData> Load(string directory)
        {
            return Directory.GetFiles(directory, "*.json")
                .OrderBy(path => path)
                .Select(path => JsonSerializer.Deserialize<LevelData>(File.ReadAllText(path), Options))
                .ToList();
        }
    }
}
