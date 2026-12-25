using CvIa.Application.JobAlerts.Ports;
using CvIa.Application.JobOffers;
using CvIa.Domain.JobAlerts;
using CvIa.Domain.JobApplications;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobSearches;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobAlerts.Readers;

/// <summary>
/// R3 : les lectures de liens partagées (UC-052 R5), jamais les offres d'un compte. Le contact du recruteur n'en sort pas : l'annonce se lit
/// sur le site.
/// </summary>
internal sealed class EfReadOffersReader(CvIaDbContext db) : IReadOffersReader
{
    private const int Latests = 300;

    public async Task<IReadOnlyList<AlertPosting>> Latest(DateOnly today, CancellationToken cancellationToken)
    {
        // Table sans user_id : des pages publiques lues une fois pour tous.
        var readings = await db.JobOfferLinkReadings.AsNoTracking()
            .OrderByDescending(r => r.ReadAt)
            .Take(Latests)
            .Select(r => new { r.Url, r.Sheet })
            .ToListAsync(cancellationToken);
        return readings
            .Where(reading => JobAlertRules.IsPublicSite(reading.Url))
            .Select(reading => (reading.Url, Sheet: JobOfferSheetJson.Deserialize(reading.Sheet)))
            .Where(reading => reading.Sheet.Title.Length > 0 && (reading.Sheet.Deadline is not { } deadline || deadline >= today))
            .Select(reading => new AlertPosting(ToPosting(reading.Url, reading.Sheet), reading.Sheet.ContractType))
            .ToList();
    }

    private static JobPosting ToPosting(string url, JobOfferSheet sheet) => new(
        ApplicationRules.OneLine(sheet.Title), ApplicationRules.OneLine(sheet.Company), ApplicationRules.OneLine(sheet.Location), TextOf(sheet), url, JobPostings.SiteOf(url), PostedOn: null);

    private static string TextOf(JobOfferSheet sheet)
    {
        string[] lines =
        [
            .. sheet.Missions.Select(mission => $"- {mission}"), string.Join(", ", sheet.Skills), sheet.Education, sheet.Experience,
            sheet.ContractType is "" or "other" ? "" : sheet.ContractType,
        ];
        return string.Join('\n', lines.Where(line => line.Length > 0));
    }
}