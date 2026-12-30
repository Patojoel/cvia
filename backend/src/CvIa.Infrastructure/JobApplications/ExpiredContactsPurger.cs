using CvIa.Domain.JobAlerts;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobSearches;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CvIa.Infrastructure.JobApplications;

/// <summary>
/// Efface ce qui ne sert plus et peut toucher un tiers : les lectures d'annonces périmées (elles portent le contact d'un recruteur),
/// les recherches de plus de 60 jours (UC-112 R10), les offres d'alerte de plus de 30 jours (UC-103) et les envois restés sans candidature (ils portent le contact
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
        // Une offre retirée dont il ne reste rien : sa recherche ou son alerte vient d'être effacée.
        await db.HiddenOffers
            .Where(h => h.HiddenAt < searches && !db.JobOffers.Any(o => o.Id == h.OfferId))
            .ExecuteDeleteAsync(cancellationToken);
        await db.JobApplicationSends.Where(s => s.ApplicationId == null).ExecuteDeleteAsync(cancellationToken);
    }
}