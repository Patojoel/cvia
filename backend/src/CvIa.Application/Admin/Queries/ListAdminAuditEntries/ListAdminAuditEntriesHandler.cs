using CvIa.Application.Shared;

namespace CvIa.Application.Admin.Queries.ListAdminAuditEntries;

public sealed class ListAdminAuditEntriesHandler(IListAdminAuditEntriesReader reader)
    : IQueryHandler<ListAdminAuditEntriesQuery, AdminAuditEntriesReadModel>
{
    public Task<AdminAuditEntriesReadModel> Handle(ListAdminAuditEntriesQuery query, CancellationToken cancellationToken) =>
        reader.Read(query, cancellationToken);
}