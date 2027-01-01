namespace CvIa.Domain.JobCatalog;

/// <summary>Comment la lecture d'une source finit pour une nuit, un contrat repris par la base.</summary>
public static class ReadingOutcomes
{
    public const string Done = "done";
    public const string Failed = "failed";
    public const string Refused = "refused";
    public const string Cut = "cut";

    public static readonly IReadOnlyList<string> All = [Done, Failed, Refused, Cut];
}

/// <summary>
/// Où en est la page d'une annonce, un contrat repris par la base. <see cref="Failed"/> se retente la nuit suivante, <see cref="Removed"/>
/// n'est plus jamais relue.
/// </summary>
public static class PageOutcomes
{
    public const string Kept = "kept";
    public const string Money = "money";
    public const string NotAnOffer = "not_an_offer";
    public const string Abroad = "abroad";
    public const string Undated = "undated";
    public const string Failed = "failed";
    public const string Removed = "removed";

    /// <summary>
    /// La raison d'une page <see cref="Kept"/> dont l'annonce vient d'une autre page : elle n'y écrit rien et ne la retire pas. Sinon une copie
    /// posée sur un site ouvert à tous détournerait le contact d'une vraie annonce, ou la ferait disparaître.
    /// </summary>
    public const string Copy = "copy";

    /// <summary>
    /// La raison d'une page <see cref="Failed"/> à laquelle le site a répondu 401, 403 ou 451 : elle n'est plus jamais demandée.
    /// </summary>
    public const string Refused = "blocked";

    /// <summary>La raison d'une page <see cref="NotAnOffer"/> dont l'annonce était déjà finie à sa première lecture.</summary>
    public const string Expired = "expired";

    /// <summary>UC-120 R6 : après autant de nuits en échec, la page est laissée de côté.</summary>
    public const int MaxFailedNights = 3;

    public static readonly IReadOnlyList<string> All = [Kept, Money, NotAnOffer, Abroad, Undated, Failed, Removed];
}

/// <summary>Les nombres du rapport d'une source (UC-120 R16), un contrat repris par la base.</summary>
public static class ReadingCounts
{
    public const string Listed = "listed";
    public const string Added = "added";
    public const string Updated = "updated";
    public const string Removed = "removed";
    public const string Duplicate = "duplicate";
    public const string Money = "money";
    public const string Waiting = "waiting";
    public const string Failed = "failed";
    public const string GivenUp = "given_up";

    public static readonly IReadOnlyList<string> All = [Listed, Added, Updated, Removed, Duplicate, Money, Waiting, Failed, GivenUp];
}