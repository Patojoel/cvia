using CvIa.Application.Shared;

namespace CvIa.Application.Billing.Queries.GetMyCreditPacks;

/// <summary>Les packs de crédits du pays de l'utilisateur connecté (UC-022).</summary>
/// <param name="UserId">Vient d'<c>ICurrentUser</c>, jamais de la requête.</param>
public sealed record GetMyCreditPacksQuery(Guid UserId) : IQuery<CreditPacksReadModel>;