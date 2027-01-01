namespace CvIa.Domain.JobCatalog;

/// <summary>Le verdict robots.txt d'une adresse de liste exacte (UC-119 R6).</summary>
public sealed record SourceRobots(string CheckedUrl, string Verdict, int? DelaySeconds, DateTimeOffset CheckedAt);

/// <summary>Les conditions d'utilisation, lues par une personne (UC-119 R6).</summary>
public sealed record SourceTerms(string Verdict, string Note, string ReviewerName, DateOnly ReviewedOn);

/// <summary>Ce que disent les conditions, un contrat repris par la base.</summary>
public static class TermsVerdicts
{
    public const string Silent = "silent";
    public const string Allowed = "allowed";
    public const string Forbidden = "forbidden";
    public const string LinkRequired = "link_required";

    public static readonly IReadOnlyList<string> All = [Silent, Allowed, Forbidden, LinkRequired];
}

/// <summary>
/// UC-119 R6 à R9 : <c>Missing</c> nomme les réponses qui manquent pour activer, <c>Refusals</c> ce qui refuse la lecture (la source
/// ne peut alors qu'être écartée).
/// </summary>
public sealed record SourceReadiness(IReadOnlyList<string> Missing, IReadOnlyList<string> Refusals)
{
    /// <summary>Le site a répondu 401, 403 ou 451 au dernier essai qui dit quelque chose.</summary>
    public const string SiteBlocked = "site_blocked";

    /// <summary>Un refus du site se lève par un nouvel essai : lui seul n'empêche pas d'essayer.</summary>
    public bool RefusesTrial => Refusals.Any(refusal => refusal != SiteBlocked);

    public static SourceReadiness Of(string? listUrl, string? mode, SourceRobots? robots, string? termsVerdict, bool isSiteBlocked)
    {
        var verdict = robots is not null && robots.CheckedUrl == listUrl ? robots.Verdict : null;
        List<string> missing = [];
        if (listUrl is null)
        {
            missing.Add("listUrl");
        }

        if (mode is null or SourceModes.Browser or SourceModes.Manual)
        {
            missing.Add("mode");
        }

        if (verdict is null or RobotsVerdicts.Unreachable)
        {
            missing.Add("robots");
        }

        if (termsVerdict is null)
        {
            missing.Add("terms");
        }

        List<string> refusals = [];
        if (verdict == RobotsVerdicts.Forbidden)
        {
            refusals.Add("robots_forbidden");
        }

        if (termsVerdict is TermsVerdicts.Forbidden or TermsVerdicts.LinkRequired)
        {
            refusals.Add($"terms_{termsVerdict}");
        }

        if (isSiteBlocked)
        {
            refusals.Add(SiteBlocked);
        }

        return new SourceReadiness(missing, refusals);
    }
}