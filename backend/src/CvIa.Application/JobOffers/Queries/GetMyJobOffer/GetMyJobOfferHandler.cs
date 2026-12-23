using CvIa.Application.Shared;
using CvIa.Domain.JobOffers.Errors;

namespace CvIa.Application.JobOffers.Queries.GetMyJobOffer;

/// <summary>Absente ou d'un autre compte : 404.</summary>
public sealed class GetMyJobOfferHandler(IMyJobOfferReader reader) : IQueryHandler<GetMyJobOfferQuery, JobOfferReadModel>
{
    public async Task<JobOfferReadModel> Handle(GetMyJobOfferQuery query, CancellationToken cancellationToken) =>
        await reader.Find(query.UserId, query.OfferId, cancellationToken) ?? throw new JobOfferNotFound();
}