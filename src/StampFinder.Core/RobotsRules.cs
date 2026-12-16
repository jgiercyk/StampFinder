using System.Text.RegularExpressions;

namespace StampFinder.Core;

/// <summary>The rules a robots.txt file gives to clients that have no group of their own ("User-agent: *").</summary>
public sealed class RobotsRules
{
    private readonly List<(bool Allow, string Path)> _rules = new();

    public static RobotsRules Parse(string text)
    {
        var rules = new RobotsRules();
        var groupApplies = false;
        var inAgentLines = false;

        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Split('#')[0].Trim();
            var colon = line.IndexOf(':');
            if (colon <= 0) continue;
            var field = line[..colon].Trim().ToLowerInvariant();
            var value = line[(colon + 1)..].Trim();

            if (field == "user-agent")
            {
                if (!inAgentLines) groupApplies = false;
                inAgentLines = true;
                if (value == "*") groupApplies = true;
                continue;
            }

            inAgentLines = false;
            if (!groupApplies || value.Length == 0) continue;
            if (field == "disallow") rules._rules.Add((false, value));
            else if (field == "allow") rules._rules.Add((true, value));
        }
        return rules;
    }

    /// <summary>Longest matching rule wins; Allow wins a tie. No matching rule means allowed.</summary>
    public bool IsAllowed(string pathAndQuery)
    {
        var allowed = true;
        var bestLength = -1;
        foreach (var (allow, path) in _rules)
        {
            if (!Matches(path, pathAndQuery)) continue;
            if (path.Length > bestLength || (path.Length == bestLength && allow))
            {
                bestLength = path.Length;
                allowed = allow;
            }
        }
        return allowed;
    }

    private static bool Matches(string rulePath, string pathAndQuery)
    {
        var anchored = rulePath.EndsWith('$');
        var body = anchored ? rulePath[..^1] : rulePath;
        var pattern = "^" + string.Join(".*", body.Split('*').Select(Regex.Escape)) + (anchored ? "$" : "");
        return Regex.IsMatch(pathAndQuery, pattern, RegexOptions.CultureInvariant, ConfigValidator.RegexTimeout);
    }
}
