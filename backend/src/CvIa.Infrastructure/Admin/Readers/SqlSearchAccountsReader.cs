using CvIa.Application.Admin.Queries.SearchAccounts;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Admin.Readers;

/// <summary>
/// Plusieurs tables : SQL pur paramétré. Lecture d'administration (aucun filtre par utilisateur) : la recherche entre par une clé primaire
/// ou un index unique (<c>ux_users_phone_number</c>, <c>ux_user_emails_verified_email</c>).
/// </summary>
internal sealed class SqlSearchAccountsReader(CvIaDbContext db) : ISearchAccountsReader
{
    public async Task<IReadOnlyList<FoundAccountReadModel>> Find(
        Guid? userId, string? e164, string? verifiedEmail, CancellationToken cancellationToken)
    {
        FormattableString sql;
        if (userId is not null)
        {
            sql = $"""
                SELECT u.id AS user_id, u.country_code, u.ui_language, r.terms_accepted_at AS registered_at, d.requested_at AS deletion_requested_at
                FROM users u
                LEFT JOIN user_registrations r ON r.user_id = u.id
                LEFT JOIN user_deletions d ON d.user_id = u.id
                WHERE u.id = {userId.Value}
                """;
        }
        else if (e164 is not null)
        {
            sql = $"""
                SELECT u.id AS user_id, u.country_code, u.ui_language, r.terms_accepted_at AS registered_at, d.requested_at AS deletion_requested_at
                FROM users u
                LEFT JOIN user_registrations r ON r.user_id = u.id
                LEFT JOIN user_deletions d ON d.user_id = u.id
                WHERE u.phone_number = {e164}
                """;
        }
        else
        {
            sql = $"""
                SELECT u.id AS user_id, u.country_code, u.ui_language, r.terms_accepted_at AS registered_at, d.requested_at AS deletion_requested_at
                FROM user_emails e
                JOIN users u ON u.id = e.user_id
                LEFT JOIN user_registrations r ON r.user_id = u.id
                LEFT JOIN user_deletions d ON d.user_id = u.id
                WHERE e.email = {verifiedEmail} AND e.verified_at IS NOT NULL
                """;
        }

        var rows = await db.Database.SqlQuery<Row>(sql).ToListAsync(cancellationToken);
        return [.. rows.Select(row => new FoundAccountReadModel(
            row.UserId, row.CountryCode, row.UiLanguage, row.RegisteredAt, row.DeletionRequestedAt))];
    }

    private sealed class Row
    {
        public Guid UserId { get; set; }
        public string CountryCode { get; set; } = "";
        public string UiLanguage { get; set; } = "";
        public DateTimeOffset? RegisteredAt { get; set; }
        public DateTimeOffset? DeletionRequestedAt { get; set; }
    }
}