using CvIa.Application.Billing.Queries.GetMyPaymentMethods;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Billing.Readers;

/// <summary>Une table, donnée de référence par pays : LINQ <c>AsNoTracking</c>, index <c>ux_payment_methods_country_position</c>.</summary>
internal sealed class EfPaymentMethodsReader(CvIaDbContext db) : IPaymentMethodsReader
{
    public async Task<PaymentMethodsReadModel> ForCountry(string countryCode, CancellationToken cancellationToken)
    {
        var methods = await db.PaymentMethods.AsNoTracking()
            .Where(m => m.CountryCode == countryCode && m.IsOpen)
            .OrderBy(m => m.Position)
            .Select(m => m.Method)
            .ToListAsync(cancellationToken);
        return new PaymentMethodsReadModel(methods);
    }
}