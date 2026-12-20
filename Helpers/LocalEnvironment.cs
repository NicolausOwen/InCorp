using System.Text.RegularExpressions;

namespace UT_WMSDotnet.Helpers;

internal static class LocalEnvironment
{
    public static void Load(string path)
    {
        if (!File.Exists(path)) return;

        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in File.ReadLines(path))
        {
            var entry = line.Trim();
            if (entry.Length == 0 || entry.StartsWith('#')) continue;
            if (entry.StartsWith("export ")) entry = entry[7..].TrimStart();
            var separator = entry.IndexOf('=');
            if (separator < 1)
                throw new FormatException("Invalid assignment in .env.");
            var key = entry[..separator].Trim();
            if (!Regex.IsMatch(key, @"^[A-Za-z_][A-Za-z0-9_]*$"))
                throw new FormatException("Invalid variable name in .env.");
            var value = entry[(separator + 1)..].Trim();
            var literal = value.StartsWith('\'');
            if (value.StartsWith('"') || literal)
            {
                if (value.Length < 2 || value[^1] != value[0])
                    throw new FormatException($"Unclosed quote for {key} in .env.");
                value = value[1..^1];
            }
            // shortcut: supports single-line assignments and ${NAME}, extend only if more dotenv syntax is needed.
            if (!literal)
                value = Regex.Replace(value, @"\$\{([A-Za-z_][A-Za-z0-9_]*)\}", match =>
                    Environment.GetEnvironmentVariable(match.Groups[1].Value)
                    ?? values.GetValueOrDefault(match.Groups[1].Value)
                    ?? throw new FormatException($"Undefined variable {match.Groups[1].Value} in .env."));
            values[key] = value;
        }

        foreach (var (key, value) in values)
            if (Environment.GetEnvironmentVariable(key) is null)
                Environment.SetEnvironmentVariable(key, value);
    }
}
