using CvIa.Application.Admin.Queries.ListAdminAuditEntries;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Admin.Readers;

/// <summary>
/// Deux tables : SQL pur. La page se choisit d'abord (index <c>(occurred_at, id)</c> ou <c>(action, occurred_at, id)</c>), puis ses
/// changements se joignent. Lecture d'administration : aucun filtre par utilisateur.
/// </summary>
internal sealed class SqlListAdminAuditEntriesReader(CvIaDbContext db) : IListAdminAuditEntriesReader
{
    public async Task<AdminAuditEntriesReadModel> Read(ListAdminAuditEntriesQuery query, CancellationToken cancellationToken)
    {
        var action = query.Action;
        // Une requête par cas : chacune garde son index.
        var total = await (action is null
            ? db.Database.SqlQuery<int>($"""SELECT count(*)::int AS "Value" FROM admin_audit_entries""")
            : db.Database.SqlQuery<int>($"""SELECT count(*)::int AS "Value" FROM admin_audit_entries WHERE action = {action}""")).SingleAsync(cancellationToken);
        var page = query.Page.Within(total);
        var rows = await (action is null
            ? db.Database.SqlQuery<Row>($"""
                WITH page AS (
                    SELECT e.id, e.actor_id, e.action, e.target_id, e.reason, e.occurred_at
                    FROM admin_audit_entries e
                    ORDER BY e.occurred_at DESC, e.id DESC
                    LIMIT {page.Size} OFFSET {page.Skip})
                SELECT p.id, p.actor_id, p.action, p.target_id, p.reason, p.occurred_at, c.field, c.before, c.after
                FROM page p
                LEFT JOIN admin_audit_changes c ON c.entry_id = p.id
                ORDER BY p.occurred_at DESC, p.id DESC, c.field
                """)
            : db.Database.SqlQuery<Row>($"""
                WITH page AS (
                    SELECT e.id, e.actor_id, e.action, e.target_id, e.reason, e.occurred_at
                    FROM admin_audit_entries e
                    WHERE e.action = {action}
                    ORDER BY e.occurred_at DESC, e.id DESC
                    LIMIT {page.Size} OFFSET {page.Skip})
                SELECT p.id, p.actor_id, p.action, p.target_id, p.reason, p.occurred_at, c.field, c.before, c.after
                FROM page p
                LEFT JOIN admin_audit_changes c ON c.entry_id = p.id
                ORDER BY p.occurred_at DESC, p.id DESC, c.field
                """)).ToListAsync(cancellationToken);

        var entries = rows.GroupBy(row => row.Id).Select(lines =>
        {
            var entry = lines.First();
            return new AdminAuditEntryReadModel(
                entry.Id,
                entry.OccurredAt,
                entry.ActorId,
                entry.Action,
                entry.TargetId,
                entry.Reason,
                [.. lines.Where(line => line.Field is not null).Select(line => new AdminAuditChangeReadModel(line.Field!, line.Before, line.After))]);
        }).ToList();
        return new AdminAuditEntriesReadModel(entries, page.Number, total);
    }

    private sealed class Row
    {
        public Guid Id { get; set; }
        public Guid? ActorId { get; set; }
        public string Action { get; set; } = "";
        public string TargetId { get; set; } = "";
        public string? Reason { get; set; }
        public DateTimeOffset OccurredAt { get; set; }
        public string? Field { get; set; }
        public string? Before { get; set; }
        public string? After { get; set; }
    }
}