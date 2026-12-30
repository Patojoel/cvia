using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Application.Shared;
using CvIa.Domain.JobApplications;
using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobApplications.Queries.ListMyOffers;

/// <summary>UC-113 : déduit l'étape (R2) et ne garde qu'une ligne par annonce, la plus avancée (R3).</summary>
public sealed class ListMyOffersHandler(IMyOffersReader reader, IQueryDispatcher queries, TimeProvider clock)
    : IQueryHandler<ListMyOffersQuery, IReadOnlyList<MyOfferReadModel>>
{
    /// <summary>Le front filtre sans rien redemander : tout le tableau part en une fois.</summary>
    private const int Limit = 500;

    private const string FromAlert = "alert";
    private const string FromCandidate = "own";

    public async Task<IReadOnlyList<MyOfferReadModel>> Handle(ListMyOffersQuery query, CancellationToken cancellationToken)
    {
        var rows = await reader.List(query.UserId, Limit, cancellationToken);
        if (rows.Count == 0)
        {
            return [];
        }

        // Une alerte cherche dans le pays du compte.
        var me = await queries.Send(new GetMeQuery(query.UserId), cancellationToken);
        var now = clock.GetUtcNow();
        return rows
            .Select(row => ToOffer(row.Origin == FromAlert ? row with { CountryCode = me.CountryCode } : row, now))
            // L'adresse d'une offre donnée est celle où postuler : plusieurs offres d'un même employeur peuvent la partager.
            .GroupBy(offer => offer.Url.Length > 0 && offer.Origin != FromCandidate ? offer.Url : offer.Id.ToString())
            .Select(same => same.OrderByDescending(offer => OfferSteps.RankOf(offer.Step)).ThenByDescending(offer => offer.IsOpened).First())
            .ToList();
    }

    private static MyOfferReadModel ToOffer(MyOfferRow row, DateTimeOffset now)
    {
        var application = row is { ApplicationId: { } id, LastSentAt: { } lastSentAt } ? ToApplication(id, lastSentAt, row, now) : null;
        return new MyOfferReadModel(
            row.Id, row.Origin, row.SearchId, row.IsOpened, row.Title, row.Company, row.Location, row.CountryCode, row.IsRemote, row.PostedOn,
            row.Deadline, row.AddedAt, row.Url, row.Url.Length > 0 ? JobPostings.SiteOf(row.Url) : "", row.Level, row.Reason,
            OfferSteps.Of(application?.Stage, row.TailoredCvId is not null), row.TailoredCvId, application);
    }

    private static OfferApplicationReadModel ToApplication(Guid id, DateTimeOffset lastSentAt, MyOfferRow row, DateTimeOffset now)
    {
        var stage = ApplicationRules.StageOf(row.LastStep);
        return new OfferApplicationReadModel(
            id, stage, stage == ApplicationStages.Interview ? row.OccursAt : null, lastSentAt,
            ApplicationRules.IsFollowUpDue(stage, row.Sends, lastSentAt, now));
    }
}