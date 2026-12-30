using CvIa.Application.Shared;

namespace CvIa.Application.JobApplications.Queries.ListMyOffers;

/// <summary>UC-113 : toutes les offres du candidat, trouvées, reçues ou données, avec l'étape où il en est.</summary>
public sealed record ListMyOffersQuery(Guid UserId) : IQuery<IReadOnlyList<MyOfferReadModel>>;