using System.Text.RegularExpressions;

namespace BrowserRouter.Core.Routing;

public static partial class CommandLineFacts
{
    public static string? GetUserDataDirectory(string? commandLine)
    {
        return MatchOption(commandLine, "user-data-dir");
    }

    public static string? GetAdsPowerProfileId(string? commandLine)
    {
        if (string.IsNullOrWhiteSpace(commandLine))
        {
            return null;
        }

        var startUrlMatch = AdsPowerStartUrlRegex().Match(commandLine);
        if (startUrlMatch.Success)
        {
            return startUrlMatch.Groups["id"].Value;
        }

        var userDataDir = GetUserDataDirectory(commandLine);
        if (string.IsNullOrWhiteSpace(userDataDir))
        {
            return null;
        }

        var leaf = Path.GetFileName(userDataDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        var separator = leaf.IndexOf('_', StringComparison.Ordinal);
        return separator > 0 ? leaf[..separator] : leaf;
    }

    private static string? MatchOption(string? commandLine, string name)
    {
        if (string.IsNullOrWhiteSpace(commandLine))
        {
            return null;
        }

        var escaped = Regex.Escape(name);
        var regex = new Regex($@"(?:^|\s)--{escaped}=(?:""(?<quoted>[^""]+)""|(?<bare>[^\s]+))", RegexOptions.IgnoreCase);
        var match = regex.Match(commandLine);
        if (!match.Success)
        {
            return null;
        }

        return match.Groups["quoted"].Success ? match.Groups["quoted"].Value : match.Groups["bare"].Value;
    }

    [GeneratedRegex(@"start\.adspower\.net/\?id=(?<id>[A-Za-z0-9_-]+)", RegexOptions.IgnoreCase)]
    private static partial Regex AdsPowerStartUrlRegex();
}
