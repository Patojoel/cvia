using CvIa.Application.Shared;

namespace CvIa.Application.Admin.Queries.ListAdminAuditEntries;

/// <summary>UC-086 : une page du journal, du plus récent au plus ancien. Réservée à l'admin (politique de la route).</summary>
/// <param name="Action">Genre d'action, ou <c>null</c> pour toutes.</param>
/// <param name="Page">La page demandée.</param>
public sealed record ListAdminAuditEntriesQuery(string? Action, PageRequest Page) : IQuery<AdminAuditEntriesReadModel>;