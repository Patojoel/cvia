namespace CvIa.Domain.JobCatalog;

/// <summary>Les verdicts de robots.txt (UC-119 R6), un contrat repris par la base.</summary>
public static class RobotsVerdicts
{
    public const string Allowed = "allowed";
    public const string Forbidden = "forbidden";
    public const string Unreachable = "unreachable";

    public static readonly IReadOnlyList<string> All = [Allowed, Forbidden, Unreachable];
}

/// <summary>Ce que le site a répondu à la demande de son robots.txt.</summary>
public enum RobotsAnswer
{
    Found,
    Missing,
    Refused,
    Silent,
}

/// <summary>La réponse à cette demande. <c>IsTruncated</c> : le fichier dépassait ce que nous en lisons, sa dernière ligne est incomplète.</summary>
public sealed record RobotsFile(RobotsAnswer Answer, string Content = "", bool IsTruncated = false);

public sealed record RobotsCheck(string Verdict, int? DelaySeconds)
{
    /// <summary>Le nom que nous donnons aux sites et sous lequel leurs règles nous visent.</summary>
    public const string Agent = "CvIaJobReader";

    public const int MaxFileBytes = 500 * 1024;

    public static RobotsCheck Of(RobotsFile file, Uri listUrl) => SiteRobots.Of(file).Check(listUrl);
}

/// <summary>Le robots.txt d'un hôte, analysé une seule fois. Son texte n'est pas gardé : il peut peser 500 Ko.</summary>
public sealed class SiteRobots
{
    private readonly string? _verdict;
    private readonly RobotsRules? _rules;

    private SiteRobots(string? verdict, RobotsRules? rules) => (_verdict, _rules) = (verdict, rules);

    public static SiteRobots Of(RobotsFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        if (file.Answer is RobotsAnswer.Refused or RobotsAnswer.Silent)
        {
            return new SiteRobots(file.Answer == RobotsAnswer.Refused ? RobotsVerdicts.Forbidden : RobotsVerdicts.Unreachable, null);
        }

        var content = file.IsTruncated ? file.Content[..(file.Content.LastIndexOfAny(['\r', '\n']) + 1)] : file.Content;
        if (file.IsTruncated && content.Length == 0)
        {
            return new SiteRobots(RobotsVerdicts.Unreachable, null);
        }

        var rules = RobotsRules.Parse(file.Answer == RobotsAnswer.Found ? content : "", RobotsCheck.Agent);
        // Trop de règles pour les juger toutes : en oublier une serait lire une page interdite.
        return rules.HasTooMany ? new SiteRobots(RobotsVerdicts.Unreachable, null) : new SiteRobots(null, rules);
    }

    public RobotsCheck Check(Uri url) =>
        _rules is null ? new RobotsCheck(_verdict!, null)
        : _rules.Allows(url) ? new RobotsCheck(RobotsVerdicts.Allowed, _rules.DelaySeconds)
        : new RobotsCheck(RobotsVerdicts.Forbidden, null);
}