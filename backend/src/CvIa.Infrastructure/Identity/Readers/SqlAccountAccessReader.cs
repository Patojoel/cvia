using CvIa.Application.Identity.Queries.GetAccountAccess;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Identity.Readers;

/// <summary>Trois tables (comptes, suppressions, rôles admin), trois lectures par clé primaire : SQL paramétré, filtré par le compte.</summary>
internal sealed class SqlAccountAccessReader(CvIaDbContext db) : IAccountAccessReader
{
    public async Task<AccountAccessReadModel> Read(Guid userId, CancellationToken cancellationToken)
    {
        var row = await db.Database.SqlQuery<AccessRow>($"""
            SELECT EXISTS (SELECT 1 FROM users u WHERE u.id = {userId}) AS account_exists,
                   EXISTS (SELECT 1 FROM user_deletions d WHERE d.user_id = {userId}) AS is_being_deleted,
                   EXISTS (SELECT 1 FROM user_admin_roles r WHERE r.user_id = {userId}) AS is_admin
            """).ToListAsync(cancellationToken);
        return new AccountAccessReadModel(row[0].AccountExists, row[0].IsBeingDeleted, row[0].IsAdmin);
    }

    private sealed class AccessRow
    {
        public bool AccountExists { get; set; }
        public bool IsBeingDeleted { get; set; }
        public bool IsAdmin { get; set; }
    }
}