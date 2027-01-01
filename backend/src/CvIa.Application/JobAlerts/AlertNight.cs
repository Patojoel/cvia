using CvIa.Application.JobAlerts.Queries.ListMyJobAlerts;
using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.JobAlerts;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;

namespace CvIa.Application.JobAlerts;

/// <summary><paramref name="Alerts"/> : les alertes qu'elle concerne, la plus ancienne d'abord. La première la compte et la vend.</summary>
public sealed record NightPosting(Guid Id, IReadOnlyList<(Guid Id, string MinLevel)> Alerts);

/// <summary>
/// UC-121 A1 : les annonces entrées dans notre base cette nuit, que le compte n'a pas encore, pour chacune de ses alertes. Aucun appel au
/// fournisseur. Un pays pas prêt n'a rien. Leur texte n'est pas lu : un écran qui affiche un nombre n'en a pas besoin.
/// </summary>
public sealed class AlertNight(IOpenPostings postings, ITradeNames tradeNames, IMyJobAlertsReader reader, TimeProvider clock)
{
    private const int MostPerAlert = 200;

    private DateOnly Today => DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);

    public async Task<IReadOnlyList<NightPosting>> Find(
        Guid userId, IEnumerable<(Guid Id, JobAlertCriteria Criteria)> alerts, string countryCode, CancellationToken cancellationToken)
    {
        if (!(await postings.ReadyCountries(cancellationToken)).Contains(countryCode))
        {
            return [];
        }

        var found = new Dictionary<Guid, List<(Guid, string)>>();
        var order = new List<Guid>();
        foreach (var (alertId, criteria) in alerts.Take(JobAlertRules.MaxAlerts))
        {
            foreach (var id in await Of(userId, criteria, countryCode, cancellationToken))
            {
                if (!found.TryGetValue(id, out var concerned))
                {
                    found[id] = concerned = [];
                    order.Add(id);
                }

                concerned.Add((alertId, criteria.MinLevel));
            }
        }

        return [.. order.Select(id => new NightPosting(id, found[id]))];
    }

    /// <summary>
    /// UC-121 A3 : celles qui restent à vendre. Avant le tour du jour il n'y en a aucune : des offres gratuites sont encore parmi elles.
    /// </summary>
    public async Task<IReadOnlyList<NightPosting>> Others(
        Guid userId, IEnumerable<(Guid Id, JobAlertCriteria Criteria)> alerts, string countryCode, CancellationToken cancellationToken) =>
        await reader.HasPassed(userId, Today, cancellationToken) ? await Find(userId, alerts, countryCode, cancellationToken) : [];

    /// <summary>Ces annonces entières, dans l'ordre demandé. Une annonce partie ou obtenue entre-temps manque.</summary>
    public async Task<IReadOnlyList<OpenPosting>> Read(
        Guid userId, List<Guid> ids, string countryCode, CancellationToken cancellationToken)
    {
        var read = await postings.List(userId, OpenPostingsCriteria.Among(ids, countryCode, Today), ids.Count, cancellationToken);
        return [.. read.OrderBy(posting => ids.IndexOf(posting.Id))];
    }

    private async Task<IReadOnlyList<Guid>> Of(
        Guid userId, JobAlertCriteria criteria, string countryCode, CancellationToken cancellationToken)
    {
        var query = new JobSearchQuery(criteria.Job, criteria.Town, countryCode, "fr", null);
        var names = await tradeNames.Find(TradeFinder.Keys(query.Job), cancellationToken);
        OpenPostingsCriteria asked;
        try
        {
            asked = OpenPostingsCriteria.Of(query, [countryCode], names, Today) with { AddedOn = Today, ContractType = criteria.ContractType };
        }
        catch (JobSearchInvalid)
        {
            // Une ville ou un métier sans mot lisible : rien, plutôt que les annonces de tout le pays.
            return [];
        }

        return await postings.Ids(userId, asked, MostPerAlert, cancellationToken);
    }
}