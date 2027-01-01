using System.Globalization;
using System.Text;

namespace CvIa.Domain.JobCatalog;

/// <summary>
/// UC-119 R6 : un fichier robots.txt lu pour un nom de robot (RFC 9309 et <c>Crawl-delay</c>). Le groupe à notre nom l'emporte sur
/// <c>*</c> ; la règle la plus longue gagne, et <c>Allow</c> à longueur égale. Le texte vient d'un site : aucune expression régulière.
/// </summary>
public sealed class RobotsRules
{
    private const int MaxDelaySeconds = 86_400;

    /// <summary>Un vrai site en écrit quelques centaines pour un robot.</summary>
    private const int MaxRules = 2_000;

    private readonly List<(bool IsAllow, string Pattern)> _rules;

    private RobotsRules(Group group) => (_rules, DelaySeconds, HasTooMany) = (group.Rules, group.DelaySeconds, group.HasTooMany);

    public bool HasTooMany { get; }

    public int? DelaySeconds { get; }

    public static RobotsRules Parse(string content, string agent)
    {
        var mine = new Group();
        var everyone = new Group();
        var isMine = false;
        var isEveryone = false;
        var hasRules = false;
        foreach (var line in content.TrimStart('\uFEFF').Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var text = line.Split('#')[0];
            var colon = text.IndexOf(':', StringComparison.Ordinal);
            if (colon < 0)
            {
                continue;
            }

            var key = text[..colon].Trim().ToLowerInvariant();
            var value = text[(colon + 1)..].Trim();
            if (key == "user-agent")
            {
                // Des lignes « user-agent » à la suite forment un seul groupe ; après une règle, un autre commence.
                if (hasRules)
                {
                    (isMine, isEveryone, hasRules) = (false, false, false);
                }

                var name = string.Concat(value.TakeWhile(c => char.IsAsciiLetter(c) || c is '-' or '_'));
                isMine |= string.Equals(name, agent, StringComparison.OrdinalIgnoreCase);
                isEveryone |= value == "*";
                mine.IsNamed |= isMine;
            }
            else if (key is "allow" or "disallow" or "crawl-delay")
            {
                hasRules = true;
                if (isMine)
                {
                    mine.Add(key, value);
                }

                if (isEveryone)
                {
                    everyone.Add(key, value);
                }
            }
        }

        return new RobotsRules(mine.IsNamed ? mine : everyone);
    }

    // Un site peut lire « //prive » ou « /x%2F..%2Fprive » comme « /prive » : interdit si l'une des deux écritures l'est.
    public bool Allows(Uri url)
    {
        var path = Normalize(url.PathAndQuery);
        return AllowsPath(path) && AllowsPath(Flattened(path));
    }

    private static string Flattened(string path)
    {
        var query = path.IndexOf('?', StringComparison.Ordinal);
        var segments = new List<string>();
        var raw = (query < 0 ? path : path[..query])
            .Replace("%2F", "/", StringComparison.Ordinal)
            .Replace("%5C", "/", StringComparison.Ordinal);
        var parts = raw.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries);
        foreach (var part in parts)
        {
            if (part == "..")
            {
                if (segments.Count > 0)
                {
                    segments.RemoveAt(segments.Count - 1);
                }
            }
            else if (part != ".")
            {
                segments.Add(part);
            }
        }

        var flat = "/" + string.Join('/', segments);
        return (raw.EndsWith('/') && segments.Count > 0 ? flat + "/" : flat) + (query < 0 ? "" : path[query..]);
    }

    private bool AllowsPath(string path)
    {
        var longestAllow = -1;
        var longestDisallow = -1;
        foreach (var (isAllow, pattern) in _rules)
        {
            var longest = isAllow ? longestAllow : longestDisallow;
            if (pattern.Length <= longest || !Matches(path, pattern))
            {
                continue;
            }

            if (isAllow)
            {
                longestAllow = pattern.Length;
            }
            else
            {
                longestDisallow = pattern.Length;
            }
        }

        return longestAllow >= longestDisallow;
    }

    // « * » vaut n'importe quelle suite, « $ » la fin de l'adresse : chaque morceau est cherché une fois, de gauche à droite.
    private static bool Matches(string path, string pattern)
    {
        var isAnchored = pattern.EndsWith('$');
        var parts = (isAnchored ? pattern[..^1] : pattern).Split('*');
        if (!path.StartsWith(parts[0], StringComparison.Ordinal))
        {
            return false;
        }

        var position = parts[0].Length;
        for (var i = 1; i < parts.Length; i++)
        {
            if (isAnchored && i == parts.Length - 1)
            {
                return path.Length - parts[i].Length >= position && path.EndsWith(parts[i], StringComparison.Ordinal);
            }

            var found = path.IndexOf(parts[i], position, StringComparison.Ordinal);
            if (found < 0)
            {
                return false;
            }

            position = found + parts[i].Length;
        }

        return !isAnchored || position == path.Length;
    }

    // Les deux côtés écrits pareil : lettres accentuées encodées, encodages inutiles défaits, majuscules dans « %XX ».
    private static string Normalize(string path)
    {
        var bytes = Encoding.UTF8.GetBytes(path);
        var normal = new StringBuilder(bytes.Length);
        for (var i = 0; i < bytes.Length; i++)
        {
            var value = bytes[i];
            if (value == '%' && i + 2 < bytes.Length && char.IsAsciiHexDigit((char)bytes[i + 1]) && char.IsAsciiHexDigit((char)bytes[i + 2]))
            {
                var decoded = byte.Parse([(char)bytes[i + 1], (char)bytes[i + 2]], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                if (char.IsAsciiLetterOrDigit((char)decoded) || (char)decoded is '-' or '.' or '_' or '~')
                {
                    normal.Append((char)decoded);
                }
                else
                {
                    normal.Append(CultureInfo.InvariantCulture, $"%{decoded:X2}");
                }

                i += 2;
            }
            else if (value >= 0x80)
            {
                normal.Append(CultureInfo.InvariantCulture, $"%{value:X2}");
            }
            else
            {
                normal.Append((char)value);
            }
        }

        return normal.ToString();
    }

    private sealed class Group
    {
        public bool IsNamed { get; set; }

        public List<(bool IsAllow, string Pattern)> Rules { get; } = [];

        public int? DelaySeconds { get; private set; }

        public bool HasTooMany { get; private set; }

        public void Add(string key, string value)
        {
            if (key == "crawl-delay")
            {
                if (double.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var seconds) && seconds > 0)
                {
                    DelaySeconds = Math.Max(DelaySeconds ?? 0, (int)Math.Min(Math.Ceiling(seconds), MaxDelaySeconds));
                }
            }
            else if (Rules.Count == MaxRules)
            {
                HasTooMany = true;
            }
            else if (value.Length > 0)
            {
                Rules.Add((key == "allow", Normalize(value)));
            }
        }
    }
}