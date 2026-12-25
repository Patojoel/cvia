using CvIa.Application.Admin.Queries.ListAdminAuditEntries;
using CvIa.Domain.Admin;

namespace CvIa.Api.Admin.Mappers;

internal static class ListAdminAuditEntriesMapper
{
    public const int DefaultLimit = 50;

    /// <summary><c>null</c> quand le genre d'action ou le curseur n'est pas compris.</summary>
    public static ListAdminAuditEntriesQuery? ToQuery(string? action, string? before, int? limit)
    {
        AuditEntriesCursor? cursor = null;
        if ((action is not null && !AdminAuditActions.All.Contains(action))
            || (before is not null && !AuditEntriesCursor.TryDecode(before, out cursor)))
        {
            return null;
        }

        return new ListAdminAuditEntriesQuery(action, cursor, limit ?? DefaultLimit);
    }
}