namespace CvIa.Application.Admin.Queries.ListAdminAuditEntries;

/// <summary>Une page du journal d'administration.</summary>
/// <param name="Entries">Les lignes, de la plus récente à la plus ancienne.</param>
/// <param name="Page">La page lue : la dernière si celle demandée n'existe pas.</param>
/// <param name="Total">Le nombre de lignes du filtre.</param>
public sealed record AdminAuditEntriesReadModel(IReadOnlyList<AdminAuditEntryReadModel> Entries, int Page, int Total);

/// <summary>Une action inscrite au journal.</summary>
/// <param name="Id">Identifiant de la ligne.</param>
/// <param name="OccurredAt">Date de l'action.</param>
/// <param name="ActorId">L'admin qui a agi ; null pour l'exploitant.</param>
/// <param name="Action">Genre d'action (ex. <c>credits.adjusted</c>).</param>
/// <param name="TargetId">L'objet : identifiant d'un compte ou d'un pack, code de pays, de devise ou de prompt.</param>
/// <param name="Reason">Le commentaire saisi, s'il y en a un.</param>
/// <param name="Changes">Les valeurs avant et après.</param>
public sealed record AdminAuditEntryReadModel(
    Guid Id,
    DateTimeOffset OccurredAt,
    Guid? ActorId,
    string Action,
    string TargetId,
    string? Reason,
    IReadOnlyList<AdminAuditChangeReadModel> Changes);

/// <summary>Une valeur changée.</summary>
/// <param name="Field">Le champ.</param>
/// <param name="Before">La valeur avant, ou null.</param>
/// <param name="After">La valeur après, ou null.</param>
public sealed record AdminAuditChangeReadModel(string Field, string? Before, string? After);