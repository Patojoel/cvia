using CvIa.Application.Admin.Queries.GetCountryCreditPacks;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Admin.Readers;

/// <summary>Trois tables : SQL pur. Données de référence, sans filtre par utilisateur : la route est réservée à l'admin.</summary>
internal sealed class SqlCountryCreditPacksReader(CvIaDbContext db) : ICountryCreditPacksReader
{
    public async Task<CountryCreditPacksReadModel?> Find(string countryCode, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<Row>($"""
            SELECT c.currency, c.version, c.featured_pack_id,
                   p.id, fr.name AS name_fr, en.name AS name_en, p.credits, p.price_minor, p.position, p.is_on_sale
            FROM billing_countries c
            LEFT JOIN credit_packs p ON p.country_code = c.country_code
            LEFT JOIN credit_pack_names fr ON fr.pack_id = p.id AND fr.language = 'fr'
            LEFT JOIN credit_pack_names en ON en.pack_id = p.id AND en.language = 'en'
            WHERE c.country_code = {countryCode}
            ORDER BY p.position, p.id
            """).ToListAsync(cancellationToken);
        if (rows.Count == 0)
        {
            return null;
        }

        return new CountryCreditPacksReadModel(
            rows[0].Currency,
            rows[0].Version,
            rows[0].FeaturedPackId,
            [.. rows.Where(row => row.Id is not null).Select(row => new AdminCreditPackReadModel(
                row.Id!.Value, row.NameFr!, row.NameEn!, row.Credits!.Value, row.PriceMinor!.Value, row.Position!.Value, row.IsOnSale!.Value))]);
    }

    private sealed class Row
    {
        public string Currency { get; set; } = "";
        public int Version { get; set; }
        public Guid? FeaturedPackId { get; set; }
        public Guid? Id { get; set; }
        public string? NameFr { get; set; }
        public string? NameEn { get; set; }
        public int? Credits { get; set; }
        public long? PriceMinor { get; set; }
        public short? Position { get; set; }
        public bool? IsOnSale { get; set; }
    }
}