using CvIa.Application.Billing.Queries.GetMyCreditPacks;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Billing.Readers;

/// <summary>
/// Deux lectures d'une table chacune (LINQ <c>AsNoTracking</c>) : les packs du pays, triés par position (UC-022 R4),
/// puis la devise du pays. Données de référence : pas de filtre par utilisateur ; le pays vient du compte du jeton (R1).
/// </summary>
internal sealed class EfCreditPacksReader(CvIaDbContext db) : ICreditPacksReader
{
    public async Task<CreditPacksReadModel> ForCountry(string countryCode, CancellationToken cancellationToken)
    {
        var packs = await db.CreditPacks.AsNoTracking()
            .Where(p => p.CountryCode == countryCode)
            .OrderBy(p => p.Position)
            .Select(p => new CreditPackReadModel(p.Id, p.Code, p.Credits, p.PriceMinor, p.IsFeatured))
            .ToListAsync(cancellationToken);
        if (packs.Count == 0)
            return CreditPacksReadModel.None; // R6 : la recharge n'est pas ouverte dans ce pays.

        var currency = await db.BillingCountries.AsNoTracking()
            .Where(c => c.CountryCode == countryCode)
            .Select(c => c.Currency)
            .SingleAsync(cancellationToken);
        return new CreditPacksReadModel(currency, packs);
    }
}