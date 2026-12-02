using System.Collections.Generic;
using System.Globalization;

namespace Match3.Cli
{
    public sealed class Options
    {
        private readonly Dictionary<string, string> _values = new();

        public string Command { get; private set; } = "";

        public static Options Parse(string[] args)
        {
            var options = new Options();
            for (var i = 0; i < args.Length; i++)
            {
                if (args[i].StartsWith("--") && i + 1 < args.Length)
                {
                    options._values[args[i].Substring(2)] = args[i + 1];
                    i++;
                }
                else if (options.Command.Length == 0)
                {
                    options.Command = args[i];
                }
            }

            return options;
        }

        public IEnumerable<string> Keys => _values.Keys;

        public string Get(string key, string fallback)
        {
            return _values.TryGetValue(key, out var value) ? value : fallback;
        }

        public int GetInt(string key, int fallback)
        {
            return _values.TryGetValue(key, out var value) ? int.Parse(value, CultureInfo.InvariantCulture) : fallback;
        }
    }
}
