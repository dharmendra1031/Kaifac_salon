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
                Load(path, overrideExisting: true);
                return path;
            }

            directory = directory.Parent;
        }

        return null;
    }

    public static IReadOnlySet<string> Load(string path, bool overrideExisting = false)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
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

            if (!string.IsNullOrWhiteSpace(key)) values[key] = value;
        }

        var loadedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, rawValue) in values)
        {
            if (!overrideExisting &&
                !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(key)))
                continue;

            var value = rawValue;
            for (var pass = 0; pass < 10; pass++)
            {
                var expanded = VariablePattern().Replace(value, match =>
                {
                    var reference = match.Groups[1].Value;
                    if (overrideExisting && values.TryGetValue(reference, out var fileValue))
                        return fileValue;
                    return Environment.GetEnvironmentVariable(reference)
                        ?? (values.TryGetValue(reference, out fileValue) ? fileValue : match.Value);
                });
                if (expanded == value) break;
                value = expanded;
            }

            Environment.SetEnvironmentVariable(key, value);
            if (!string.IsNullOrWhiteSpace(value)) loadedKeys.Add(key);
        }

        return loadedKeys;
    }

    [GeneratedRegex(@"\$\{([A-Za-z_][A-Za-z0-9_]*)\}", RegexOptions.CultureInvariant)]
    private static partial Regex VariablePattern();
}
