using CvIa.Domain.Billing;
using CvIa.Domain.Billing.Errors;
using CvIa.Domain.Billing.Payments;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Billing.Persistence;

/// <summary>
/// Un agrégat sur quatre tables (réglages du pays, packs, noms, moyens), une seule <c>version</c> (T3), jeton de concurrence. Rien n'est
/// écrit quand aucun fait n'a eu lieu (RC4). Aucun pack n'est supprimé (UC-079 R1).
/// </summary>
internal sealed class EfBillingCountryRepository(CvIaDbContext db, OutboxWriter outbox) : IBillingCountryRepository
{
    private const string French = "fr";
    private const string English = "en";

    public async Task<BillingCountry> Get(string countryCode, CancellationToken cancellationToken)
    {
        var country = await db.BillingCountries.SingleOrDefaultAsync(c => c.CountryCode == countryCode, cancellationToken)
            ?? throw new BillingCountryNotFound();
        var packs = await db.CreditPacks.Where(p => p.CountryCode == countryCode).ToListAsync(cancellationToken);
        var packIds = packs.Select(p => p.Id).ToList();
        var names = await db.CreditPackNames.Where(n => packIds.Contains(n.PackId)).ToListAsync(cancellationToken);
        var methods = await db.PaymentMethods.Where(m => m.CountryCode == countryCode).ToListAsync(cancellationToken);

        string NameOf(Guid packId, string language) => names.Single(n => n.PackId == packId && n.Language == language).Name;

        return BillingCountry.Restore(
            country.CountryCode,
            country.Currency,
            country.WelcomeBonusCredits,
            country.FeaturedPackId,
            packs.Select(p => new CreditPack(p.Id, NameOf(p.Id, French), NameOf(p.Id, English), p.Credits, p.PriceMinor, p.Position, p.IsOnSale)),
            methods.Select(m => new PaymentMethodSetting(MethodOf(m.Method), m.Provider, m.Position, m.IsOpen)),
            country.Version);
    }

    public Task Save(BillingCountry country, CancellationToken cancellationToken)
    {
        var events = country.PullEvents();
        if (events.Count == 0)
        {
            return Task.CompletedTask;
        }

        var record = db.BillingCountries.Local.Single(c => c.CountryCode == country.CountryCode);
        record.WelcomeBonusCredits = country.WelcomeBonusCredits;
        record.FeaturedPackId = country.FeaturedPackId;
        db.Entry(record).Property(c => c.Version).OriginalValue = country.Version;
        record.Version = country.Version + 1;

        foreach (var pack in country.Packs)
        {
            var row = db.CreditPacks.Local.SingleOrDefault(p => p.Id == pack.Id);
            if (row is null)
            {
                db.CreditPacks.Add(new CreditPackRecord
                {
                    Id = pack.Id,
                    CountryCode = country.CountryCode,
                    Credits = pack.Credits,
                    PriceMinor = pack.PriceMinor,
                    Position = pack.Position,
                    IsOnSale = pack.IsOnSale,
                });
                db.CreditPackNames.AddRange(
                    new CreditPackNameRecord { PackId = pack.Id, Language = French, Name = pack.NameFr },
                    new CreditPackNameRecord { PackId = pack.Id, Language = English, Name = pack.NameEn });
                continue;
            }

            row.Credits = pack.Credits;
            row.PriceMinor = pack.PriceMinor;
            row.Position = pack.Position;
            row.IsOnSale = pack.IsOnSale;
            db.CreditPackNames.Local.Single(n => n.PackId == pack.Id && n.Language == French).Name = pack.NameFr;
            db.CreditPackNames.Local.Single(n => n.PackId == pack.Id && n.Language == English).Name = pack.NameEn;
        }

        foreach (var method in country.Methods)
        {
            var code = PaymentMethodCodes.Of(method.Method);
            db.PaymentMethods.Local.Single(m => m.CountryCode == country.CountryCode && m.Method == code).IsOpen = method.IsOpen;
        }

        outbox.Add(events);
        return Task.CompletedTask;
    }

    private static PaymentMethod MethodOf(string code) =>
        PaymentMethodCodes.TryParse(code, out var method)
            ? method
            : throw new InvalidOperationException("Moyen de paiement inconnu en base : ck_payment_methods_method aurait dû le refuser.");
}