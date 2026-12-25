using CvIa.Domain.Billing;
using CvIa.Domain.Billing.Errors;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Billing.Persistence;

internal sealed class EfUsdExchangeRateRepository(CvIaDbContext db, OutboxWriter outbox) : IUsdExchangeRateRepository
{
    public async Task<UsdExchangeRate> Get(string currency, CancellationToken cancellationToken)
    {
        var record = await db.UsdExchangeRates.SingleOrDefaultAsync(r => r.Currency == currency, cancellationToken);
        if (record is not null)
        {
            return UsdExchangeRate.Restore(record.Currency, record.MinorPerUsd, record.SetAt, record.Version);
        }

        return await db.BillingCountries.AnyAsync(c => c.Currency == currency, cancellationToken)
            ? UsdExchangeRate.Unset(currency)
            : throw new CurrencyNotFound();
    }

    public Task Save(UsdExchangeRate rate, CancellationToken cancellationToken)
    {
        var events = rate.PullEvents();
        if (events.Count == 0)
        {
            return Task.CompletedTask;
        }

        if (rate.IsNew)
        {
            // Version 1 : un second admin qui a lu « pas de taux » (version 0) sera refusé.
            db.UsdExchangeRates.Add(new UsdExchangeRateRecord
            {
                Currency = rate.Currency,
                MinorPerUsd = rate.MinorPerUsd,
                SetAt = rate.SetAt,
                Version = 1,
            });
        }
        else
        {
            var record = db.UsdExchangeRates.Local.Single(r => r.Currency == rate.Currency);
            record.MinorPerUsd = rate.MinorPerUsd;
            record.SetAt = rate.SetAt;
            db.Entry(record).Property(r => r.Version).OriginalValue = rate.Version;
            record.Version = rate.Version + 1;
        }

        outbox.Add(events);
        return Task.CompletedTask;
    }
}