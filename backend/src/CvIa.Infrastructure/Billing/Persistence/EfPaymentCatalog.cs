using CvIa.Domain.Billing.Payments;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Billing.Persistence;

/// <summary>Le prix et la devise relus en base au moment de payer (UC-023 R2, R3), jamais pris dans la requête.</summary>
internal sealed class EfPaymentCatalog(CvIaDbContext db) : IPaymentCatalog
{
    public async Task<PaymentPack?> FindPack(Guid packId, string countryCode, CancellationToken cancellationToken)
    {
        var pack = await db.CreditPacks.AsNoTracking()
            .Where(p => p.Id == packId && p.CountryCode == countryCode && p.IsOnSale)
            .Select(p => new { p.Id, p.Credits, p.PriceMinor })
            .SingleOrDefaultAsync(cancellationToken);
        if (pack is null)
        {
            return null;
        }

        var currency = await db.BillingCountries.AsNoTracking()
            .Where(c => c.CountryCode == countryCode)
            .Select(c => c.Currency)
            .SingleAsync(cancellationToken);
        return new PaymentPack(pack.Id, pack.Credits, pack.PriceMinor, currency);
    }

    public Task<bool> HasPack(Guid packId, string countryCode, CancellationToken cancellationToken) =>
        db.CreditPacks.AsNoTracking().AnyAsync(p => p.Id == packId && p.CountryCode == countryCode, cancellationToken);

    public Task<string?> ProviderFor(string countryCode, PaymentMethod method, CancellationToken cancellationToken)
    {
        var code = PaymentMethodCodes.Of(method);
        return db.PaymentMethods.AsNoTracking()
            .Where(m => m.CountryCode == countryCode && m.Method == code && m.IsOpen)
            .Select(m => m.Provider)
            .SingleOrDefaultAsync(cancellationToken);
    }
}