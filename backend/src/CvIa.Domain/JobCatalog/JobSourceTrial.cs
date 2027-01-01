namespace CvIa.Domain.JobCatalog;

/// <summary>
/// Une annonce telle que la page ou l'assistant la donne : un texte non fiable, rien n'y est encore vérifié. <c>PostedOn</c> et
/// <c>Deadline</c> sont les extraits qui disent ces dates, jamais des dates calculées ailleurs. <c>IsStructured</c> : elle vient du bloc
/// <c>JobPosting</c> de la page.
/// </summary>
public sealed record PostingDraft(
    string? Title = null,
    string? Company = null,
    string? Location = null,
    string? ContractType = null,
    string? Salary = null,
    string? PostedOn = null,
    string? Deadline = null,
    bool IsRemote = false,
    bool IsResidentsOnly = false,
    IReadOnlyList<string>? Missions = null,
    IReadOnlyList<string>? Skills = null,
    string? Email = null,
    string? Phone = null,
    string? Language = null,
    bool IsStructured = false,
    string? Country = null);

/// <summary>Ce qui serait gardé d'une annonce, champs vides compris. Jamais le contact : seulement s'il y en a un.</summary>
public sealed record CatalogReading(
    string Url,
    string Title,
    string Company,
    string Location,
    string ContractType,
    string Salary,
    DateOnly? PostedOn,
    DateOnly? Deadline,
    bool IsRemote,
    bool IsResidentsOnly,
    IReadOnlyList<string> Missions,
    IReadOnlyList<string> Skills,
    bool HasContact,
    bool ReadByAi);

/// <summary>Une page que l'essai n'a pas gardée, et pourquoi (un code).</summary>
public sealed record RefusedPage(string Url, string Reason);

/// <summary>UC-119 R10 : ce qu'un essai a donné. <c>Failure</c> : pourquoi la liste n'a pas été lue, sinon <c>null</c>.</summary>
public sealed record TrialReport(
    int LinksFound,
    string? Failure,
    string? SuggestedLinkFilter,
    IReadOnlyList<CatalogReading> Postings,
    IReadOnlyList<RefusedPage> Refused)
{
    public const int MaxPages = 5;

    /// <summary>UC-119 R11 : un essai réussit avec au moins une annonce lue, avec son poste.</summary>
    public int ReadCount => Postings.Count(posting => posting.Title.Length > 0);

    /// <summary>Le site a refusé la liste ou une page (401, 403, 451).</summary>
    public bool IsBlockedBySite => Failure == "blocked" || Refused.Any(page => page.Reason == "blocked");
}

/// <summary>Un essai d'une source sur une révision de son accès. <c>Report</c> : vide tant que la tâche n'a pas fini.</summary>
public sealed record JobSourceTrial(Guid JobId, Guid SourceId, int Revision, DateTimeOffset RequestedAt, TrialReport? Report = null);