using System.ComponentModel.DataAnnotations;

using CvIa.Application.JobAlerts.Ports;
using CvIa.Domain.JobSearches;
using CvIa.Infrastructure.JobSearches.Persistence;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.JobAlerts.Persistence;

/// <summary>Section <c>JobAlerts</c>.</summary>
internal sealed class JobAlertsOptions
{
    public const string SectionName = "JobAlerts";

    /// <summary>R3 : recherches payées au fournisseur pour les alertes, par jour, tous comptes réunis. 0 : seulement les annonces déjà lues.</summary>
    [Range(0, 10_000)]
    public int SearchesPerDay { get; set; } = 10;
}

/// <summary>Tables sans compte : des annonces publiques, retrouvées par le résumé de la recherche (métier, ville, pays, langue).</summary>
internal sealed class EfAlertSearches(CvIaDbContext db, IOptions<JobAlertsOptions> options) : IAlertSearches
{
    public int SearchesPerDay => options.Value.SearchesPerDay;

    public async Task<AlertSearch?> Find(string queryHash, CancellationToken cancellationToken) =>
        await db.AlertSearches.AsNoTracking().SingleOrDefaultAsync(s => s.QueryHash == queryHash, cancellationToken) is { } record
            ? new AlertSearch(record.QueryHash, JobSearchJson.Deserialize<List<JobPosting>>(record.Postings), record.SearchedAt)
            : null;

    public Task<int> CountSince(DateTimeOffset since, CancellationToken cancellationToken) =>
        db.AlertSearches.CountAsync(s => s.SearchedAt >= since, cancellationToken);

    public async Task Put(AlertSearch search, CancellationToken cancellationToken)
    {
        var record = await db.AlertSearches.SingleOrDefaultAsync(s => s.QueryHash == search.QueryHash, cancellationToken);
        if (record is null)
        {
            record = new AlertSearchRecord { QueryHash = search.QueryHash };
            db.AlertSearches.Add(record);
        }

        record.Postings = JobSearchJson.Serialize(search.Postings);
        record.SearchedAt = search.SearchedAt;
    }
}