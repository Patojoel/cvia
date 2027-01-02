using CvIa.Application.Admin.Queries.ListAdminAuditEntries;
using CvIa.Application.Shared;
using CvIa.Domain.Admin;

namespace CvIa.Api.Admin.Mappers;

internal static class ListAdminAuditEntriesMapper
{
    /// <summary><c>null</c> quand le genre d'action n'est pas compris.</summary>
    public static ListAdminAuditEntriesQuery? ToQuery(string? action, int? page, int? size) =>
        action is not null && !AdminAuditActions.All.Contains(action)
            ? null
            : new ListAdminAuditEntriesQuery(action, PageRequest.Of(page, size));
}