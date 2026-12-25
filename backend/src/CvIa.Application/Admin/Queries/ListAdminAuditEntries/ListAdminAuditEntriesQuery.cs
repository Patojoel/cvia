using CvIa.Application.Shared;

namespace CvIa.Application.Admin.Queries.ListAdminAuditEntries;

/// <summary>UC-086 : une page du journal, du plus récent au plus ancien. Réservée à l'admin (politique de la route).</summary>
/// <param name="Action">Genre d'action, ou <c>null</c> pour toutes.</param>
/// <param name="Before">Le curseur de la page précédente, ou <c>null</c> pour la première.</param>
/// <param name="Limit">Nombre de lignes au plus.</param>
public sealed record ListAdminAuditEntriesQuery(string? Action, AuditEntriesCursor? Before, int Limit) : IQuery<AdminAuditEntriesReadModel>;