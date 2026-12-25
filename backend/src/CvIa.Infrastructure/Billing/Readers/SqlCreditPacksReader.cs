using CvIa.Application.Billing.Queries.GetMyCreditPacks;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Billing.Readers;

/// <summary>
/// Trois tables : SQL pur. Les packs en vente du pays, triés par position (UC-022 R4), avec leur nom dans la langue du compte. Données de
/// référence : pas de filtre par utilisateur ; le pays et la langue viennent du compte du jeton (R1).
/// </summary>
internal sealed class SqlCreditPacksReader(CvIaDbContext db) : ICreditPacksReader
{
    public async Task<CreditPacksReadModel> ForCountry(string countryCode, string language, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<Row>($"""
            SELECT c.currency,
                   p.id,
                   n.name,
                   p.credits,
                   p.price_minor,
                   (c.featured_pack_id IS NOT DISTINCT FROM p.id) AS is_featured
            FROM billing_countries c
            JOIN credit_packs p ON p.country_code = c.country_code AND p.is_on_sale
            JOIN credit_pack_names n ON n.pack_id = p.id AND n.language = {language}
            WHERE c.country_code = {countryCode}
            ORDER BY p.position, p.id
            """).ToListAsync(cancellationToken);
        return rows.Count == 0
            ? CreditPacksReadModel.None // R6 : la recharge n'est pas ouverte dans ce pays.
            : new CreditPacksReadModel(
                rows[0].Currency,
                [.. rows.Select(row => new CreditPackReadModel(row.Id, row.Name, row.Credits, row.PriceMinor, row.IsFeatured))]);
    }

    private sealed class Row
    {
        public string Currency { get; set; } = "";
        public Guid Id { get; set; }
        public string Name { get; set; } = "";
        public int Credits { get; set; }
        public long PriceMinor { get; set; }
        public bool IsFeatured { get; set; }
    }
}