namespace CvIa.Application.Admin.Queries.ListAdminAuditEntries;

public interface IListAdminAuditEntriesReader
{
    /// <summary><paramref name="count"/> lignes au plus, de la plus récente à la plus ancienne, après le curseur.</summary>
    Task<IReadOnlyList<AdminAuditEntryReadModel>> List(string? action, AuditEntriesCursor? before, int count, CancellationToken cancellationToken);
}