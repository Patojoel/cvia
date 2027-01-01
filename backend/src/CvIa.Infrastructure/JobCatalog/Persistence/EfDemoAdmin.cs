using CvIa.Application.JobCatalog.Ports;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobCatalog.Persistence;

internal sealed class EfDemoAdmin(CvIaDbContext db) : IDemoAdmin
{
    public async Task<Guid?> Find(CancellationToken cancellationToken) =>
        await db.UserAdminRoles.OrderBy(r => r.GrantedAt).Select(r => (Guid?)r.UserId).FirstOrDefaultAsync(cancellationToken);
}