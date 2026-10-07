using System.Text.RegularExpressions;

namespace Salon.Infrastructure.Configuration;

public static partial class EnvironmentFileLoader
{
    public static string? LoadFromCurrentDirectory(string fileName = ".env")
    {
        var directory = new DirectoryInfo(Directory.GetCurrentDirectory());

        while (directory is not null)
        {
            var path = Path.Combine(directory.FullName, fileName);
            if (File.Exists(path))
            {
                Load(path);
                return path;
            }

            directory = directory.Parent;
        }

        return null;
    }

    public static IReadOnlySet<string> Load(string path, bool overrideExisting = false)
    {
        var loadedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var rawLine in File.ReadLines(path))
        {
            var line = rawLine.Trim();
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
            {
                continue;
            }

            if (line.StartsWith("export ", StringComparison.OrdinalIgnoreCase))
            {
                line = line[7..].Trim();
            }

            var separatorIndex = line.IndexOf('=');
            if (separatorIndex <= 0)
            {
                continue;
            }

            var key = line[..separatorIndex].Trim();
            var value = line[(separatorIndex + 1)..].Trim();

            if (value.Length >= 2 &&
                ((value.StartsWith('"') && value.EndsWith('"')) ||
                 (value.StartsWith('\'') && value.EndsWith('\''))))
            {
                value = value[1..^1];
            }

            if (string.IsNullOrWhiteSpace(key) ||
                (!overrideExisting &&
                 !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(key))))
            {
                continue;
            }

            value = VariablePattern().Replace(
                value,
                match => Environment.GetEnvironmentVariable(match.Groups[1].Value) ?? match.Value);

            Environment.SetEnvironmentVariable(key, value);
            if (!string.IsNullOrWhiteSpace(value))
                loadedKeys.Add(key);
        }

        return loadedKeys;
    }

    [GeneratedRegex(@"\$\{([A-Za-z_][A-Za-z0-9_]*)\}", RegexOptions.CultureInvariant)]
    private static partial Regex VariablePattern();
}
