using CvIa.Domain.Referrals;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Referrals.Persistence;

internal sealed class EfReferralCodeRepository(CvIaDbContext db) : IReferralCodeRepository
{
    public Task<bool> HasCode(Guid userId, CancellationToken cancellationToken) =>
        db.ReferralCodes.AnyAsync(c => c.UserId == userId, cancellationToken);

    public Task<Guid?> OwnerOf(string code, CancellationToken cancellationToken) =>
        db.ReferralCodes.Where(c => c.Code == code).Select(c => (Guid?)c.UserId).SingleOrDefaultAsync(cancellationToken);

    public Task Add(ReferralCode code, CancellationToken cancellationToken)
    {
        db.ReferralCodes.Add(new ReferralCodeRecord { UserId = code.Id, Code = code.Code, CreatedAt = code.CreatedAt });
        return Task.CompletedTask;
    }
}