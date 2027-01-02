namespace CvIa.Application.Admin.Queries.ListAdminAuditEntries;

public interface IListAdminAuditEntriesReader
{
    Task<AdminAuditEntriesReadModel> Read(ListAdminAuditEntriesQuery query, CancellationToken cancellationToken);
}