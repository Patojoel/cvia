using CvIa.Application.Admin.Queries.ListCountrySettings;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Admin.Readers;

/// <summary>Trois tables de référence (quelques lignes) : SQL pur.</summary>
internal sealed class SqlListCountrySettingsReader(CvIaDbContext db) : IListCountrySettingsReader
{
    public async Task<IReadOnlyList<CountrySettingsRow>> All(CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<Row>($"""
            SELECT c.code, c.is_active, c.default_language, c.version AS language_version,
                   b.currency, b.welcome_bonus_credits, b.version AS billing_version,
                   r.minor_per_usd, CASE WHEN b.currency IS NULL THEN NULL ELSE coalesce(r.version, 0) END AS rate_version
            FROM countries c
            LEFT JOIN billing_countries b ON b.country_code = c.code
            LEFT JOIN usd_exchange_rates r ON r.currency = b.currency
            ORDER BY c.code
            """).ToListAsync(cancellationToken);
        return [.. rows.Select(row => new CountrySettingsRow(
            row.Code, row.IsActive, row.DefaultLanguage, row.LanguageVersion, row.Currency, row.WelcomeBonusCredits, row.BillingVersion,
            row.MinorPerUsd, row.RateVersion))];
    }

    private sealed class Row
    {
        public string Code { get; set; } = "";
        public bool IsActive { get; set; }
        public string DefaultLanguage { get; set; } = "";
        public int LanguageVersion { get; set; }
        public string? Currency { get; set; }
        public int? WelcomeBonusCredits { get; set; }
        public int? BillingVersion { get; set; }
        public long? MinorPerUsd { get; set; }
        public int? RateVersion { get; set; }
    }
}