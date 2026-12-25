using CvIa.Domain.JobOffers;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CvIa.Infrastructure.JobApplications;

/// <summary>
/// Efface ce qui ne sert plus et peut toucher un tiers : les lectures d'annonces périmées (elles portent le contact d'un recruteur) et
/// les envois restés sans candidature (ils portent le contact d'un employeur).
/// </summary>
internal sealed class ExpiredContactsPurger(IServiceScopeFactory scopes, TimeProvider clock)
{
    public async Task RunOnce(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();
        var readings = clock.GetUtcNow() - JobOfferLinks.ReuseFor;
        await db.JobOfferLinkReadings.Where(r => r.ReadAt < readings).ExecuteDeleteAsync(cancellationToken);
        await db.JobApplicationSends.Where(s => s.ApplicationId == null).ExecuteDeleteAsync(cancellationToken);
    }
}