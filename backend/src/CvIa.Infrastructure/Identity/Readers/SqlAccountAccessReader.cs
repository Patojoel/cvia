using CvIa.Application.Identity.Queries.GetAccountAccess;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Identity.Readers;

/// <summary>Deux tables (comptes et suppressions), deux lectures par clé primaire : SQL paramétré, filtré par le compte.</summary>
internal sealed class SqlAccountAccessReader(CvIaDbContext db) : IAccountAccessReader
{
    public async Task<bool> IsOpen(Guid userId, CancellationToken cancellationToken) =>
        await db.Database.SqlQuery<bool>($"""
            SELECT (EXISTS (SELECT 1 FROM users u WHERE u.id = {userId})
                AND NOT EXISTS (SELECT 1 FROM user_deletions d WHERE d.user_id = {userId})) AS "Value"
            """).SingleAsync(cancellationToken);
}