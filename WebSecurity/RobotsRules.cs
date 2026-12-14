namespace XUI.WebSecurity;

/// <summary>
/// Minimal robots.txt parser: user-agent groups with Allow/Disallow prefix
/// rules (* wildcards handled by prefix-before-*), longest match wins.
/// </summary>
public sealed partial class RobotsRules
{
    private readonly List<Group> _groups = [];

    public static RobotsRules Parse(string text)
    {
        var rules = new RobotsRules();
        var agents = new List<string>();
        var current = new List<(bool Allow, string Prefix)>();
        bool inRules = false;

        void Flush()
        {
            if (agents.Count > 0)
            {
                rules._groups.Add(new Group(new List<string>(agents), new List<(bool, string)>(current)));
            }

            agents.Clear();
            current.Clear();
            inRules = false;
        }

        foreach (string rawLine in text.Replace("\r\n", "\n").Split('\n'))
        {
            string line = rawLine;
            int comment = line.IndexOf('#');
            if (comment >= 0)
            {
                line = line[..comment];
            }

            line = line.Trim();
            if (line.Length == 0)
            {
                continue;
            }

            int colon = line.IndexOf(':');
            if (colon < 0)
            {
                continue;
            }

            string field = line[..colon].Trim().ToLowerInvariant();
            string value = line[(colon + 1)..].Trim();

            if (field == "user-agent")
            {
                if (inRules)
                {
                    Flush();
                }

                agents.Add(value.ToLowerInvariant());
            }
            else if (field is "allow" or "disallow")
            {
                inRules = true;
                if (value.Length == 0)
                {
                    continue;
                }

                if (value.EndsWith('$'))
                {
                    value = value[..^1];
                }

                int star = value.IndexOf('*');
                if (star >= 0)
                {
                    value = value[..star];
                }

                current.Add((field == "allow", value));
            }
        }

        Flush();
        return rules;
    }

    public bool IsAllowed(string path, string userAgent = "*")
    {
        Group? group = _groups.FirstOrDefault(g =>
                g.Agents.Contains(userAgent.ToLowerInvariant(), StringComparer.Ordinal))
            ?? _groups.FirstOrDefault(g => g.Agents.Contains("*"));
        if (group == null)
        {
            return true;
        }

        string? best = null;
        bool allowed = true;
        foreach (var (isAllow, prefix) in group.Rules)
        {
            if (!path.StartsWith(prefix, StringComparison.Ordinal))
            {
                continue;
            }

            if (best == null || prefix.Length > best.Length)
            {
                best = prefix;
                allowed = isAllow;
            }
        }

        return allowed;
    }
}
