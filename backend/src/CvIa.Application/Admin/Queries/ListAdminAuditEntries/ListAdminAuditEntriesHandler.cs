using CvIa.Application.Shared;

namespace CvIa.Application.Admin.Queries.ListAdminAuditEntries;

public sealed class ListAdminAuditEntriesHandler(IListAdminAuditEntriesReader reader)
    : IQueryHandler<ListAdminAuditEntriesQuery, AdminAuditEntriesReadModel>
{
    public async Task<AdminAuditEntriesReadModel> Handle(ListAdminAuditEntriesQuery query, CancellationToken cancellationToken)
    {
        // Une ligne de plus que demandé dit s'il reste une page.
        var entries = await reader.List(query.Action, query.Before, query.Limit + 1, cancellationToken);
        if (entries.Count <= query.Limit)
        {
            return new AdminAuditEntriesReadModel(entries, NextCursor: null);
        }

        var page = entries.Take(query.Limit).ToList();
        return new AdminAuditEntriesReadModel(page, new AuditEntriesCursor(page[^1].OccurredAt, page[^1].Id).Encode());
    }
}