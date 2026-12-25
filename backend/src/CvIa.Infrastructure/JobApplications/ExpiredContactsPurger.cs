using CvIa.Domain.JobAlerts;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobSearches;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CvIa.Infrastructure.JobApplications;

/// <summary>
/// Efface ce qui ne sert plus et peut toucher un tiers : les lectures d'annonces périmées (elles portent le contact d'un recruteur),
/// les recherches et les offres d'alerte de plus de 30 jours (UC-096, UC-103) et les envois restés sans candidature (ils portent le contact
/// d'un employeur).
/// </summary>
internal sealed class ExpiredContactsPurger(IServiceScopeFactory scopes, TimeProvider clock)
{
    public async Task RunOnce(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();
        var readings = clock.GetUtcNow() - JobOfferLinks.ReuseFor;
        await db.JobOfferLinkReadings.Where(r => r.ReadAt < readings).ExecuteDeleteAsync(cancellationToken);
        var searches = clock.GetUtcNow() - JobSearchRules.KeepFor;
        await db.JobSearches.Where(s => s.RequestedAt < searches).ExecuteDeleteAsync(cancellationToken);
        var alerts = clock.GetUtcNow() - JobAlertRules.KeepFor;
        await db.JobAlertOffers.Where(o => o.FoundAt < alerts).ExecuteDeleteAsync(cancellationToken);
        await db.AlertSearches.Where(s => s.SearchedAt < alerts).ExecuteDeleteAsync(cancellationToken);
        await db.DailyNotices.Where(n => n.RecordedAt < alerts).ExecuteDeleteAsync(cancellationToken);
        await db.JobApplicationSends.Where(s => s.ApplicationId == null).ExecuteDeleteAsync(cancellationToken);
    }
}