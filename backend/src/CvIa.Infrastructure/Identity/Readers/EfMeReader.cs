using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Identity.Readers;

/// <summary>Quatre tables : SQL pur paramétré, filtré par l'identifiant de l'utilisateur du jeton.</summary>
internal sealed class EfMeReader(CvIaDbContext db) : IMeReader
{
    public async Task<MeReadModel?> Find(Guid userId, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<MeRow>($"""
            SELECT u.id AS id,
                   u.country_code AS country_code,
                   u.ui_language AS ui_language,
                   u.phone_number AS phone_number,
                   e.email AS email,
                   (e.verified_at IS NOT NULL) AS email_verified,
                   (g.user_id IS NOT NULL) AS has_google_sign_in,
                   (a.user_id IS NOT NULL) AS is_admin
            FROM users u
            LEFT JOIN user_emails e ON e.user_id = u.id
            LEFT JOIN user_google_identities g ON g.user_id = u.id
            LEFT JOIN user_admin_roles a ON a.user_id = u.id
            WHERE u.id = {userId}
            """).ToListAsync(cancellationToken);

        return rows.Select(row => new MeReadModel(row.Id, row.CountryCode, row.UiLanguage, row.PhoneNumber, row.Email, row.EmailVerified, row.HasGoogleSignIn, row.IsAdmin))
            .SingleOrDefault();
    }

    private sealed class MeRow
    {
        public Guid Id { get; set; }
        public string CountryCode { get; set; } = "";
        public string UiLanguage { get; set; } = "";
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public bool EmailVerified { get; set; }
        public bool HasGoogleSignIn { get; set; }
        public bool IsAdmin { get; set; }
    }
}