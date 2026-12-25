using CvIa.Application.Admin.Queries.GetCountryPaymentMethods;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Admin.Readers;

/// <summary>Deux tables : SQL pur. Données de référence, sans filtre par utilisateur : la route est réservée à l'admin.</summary>
internal sealed class SqlCountryPaymentMethodsReader(CvIaDbContext db) : ICountryPaymentMethodsReader
{
    public async Task<CountryPaymentMethodsReadModel?> Find(string countryCode, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<Row>($"""
            SELECT c.version, m.method, m.provider, m.position, m.is_open
            FROM billing_countries c
            LEFT JOIN payment_methods m ON m.country_code = c.country_code
            WHERE c.country_code = {countryCode}
            ORDER BY m.position, m.method
            """).ToListAsync(cancellationToken);
        return rows.Count == 0
            ? null
            : new CountryPaymentMethodsReadModel(
                rows[0].Version,
                [.. rows.Where(row => row.Method is not null).Select(row =>
                    new AdminPaymentMethodReadModel(row.Method!, row.Provider!, row.Position!.Value, row.IsOpen!.Value))]);
    }

    private sealed class Row
    {
        public int Version { get; set; }
        public string? Method { get; set; }
        public string? Provider { get; set; }
        public short? Position { get; set; }
        public bool? IsOpen { get; set; }
    }
}