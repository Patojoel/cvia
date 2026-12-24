using CvIa.Domain.JobApplications;
using CvIa.Domain.JobOffers;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CvIa.Infrastructure.JobApplications;

/// <summary>
/// Efface ce qui ne sert plus et peut toucher un tiers : les lectures d'annonces périmées (elles portent le contact d'un recruteur) et
/// les envois détachés, gardés pour la seule limite des dernières 24 heures.
/// </summary>
internal sealed class ExpiredContactsPurger(IServiceScopeFactory scopes, TimeProvider clock)
{
    public async Task RunOnce(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();
        var now = clock.GetUtcNow();
        var readings = now - JobOfferLinks.ReuseFor;
        var sends = now - ApplicationRules.DailyWindow;
        await db.JobOfferLinkReadings.Where(r => r.ReadAt < readings).ExecuteDeleteAsync(cancellationToken);
        await db.JobApplicationSends.Where(s => s.ApplicationId == null && s.SentAt < sends).ExecuteDeleteAsync(cancellationToken);
    }
}