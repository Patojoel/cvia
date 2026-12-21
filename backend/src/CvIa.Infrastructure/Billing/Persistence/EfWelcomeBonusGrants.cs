using CvIa.Domain.Billing;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Billing.Persistence;

internal sealed class EfWelcomeBonusGrants(CvIaDbContext db) : IWelcomeBonusGrants
{
    public Task<bool> HasBeenGranted(byte[] phoneNumberFingerprint, CancellationToken cancellationToken) =>
        db.WelcomeBonusGrants.AsNoTracking().AnyAsync(g => g.PhoneNumberFingerprint == phoneNumberFingerprint, cancellationToken);

    public Task Add(byte[] phoneNumberFingerprint, DateTimeOffset grantedAt, CancellationToken cancellationToken)
    {
        db.WelcomeBonusGrants.Add(new WelcomeBonusGrantRecord { PhoneNumberFingerprint = phoneNumberFingerprint, GrantedAt = grantedAt });
        return Task.CompletedTask;
    }
}