using CvIa.Application.Shared;

namespace CvIa.Application.Billing.Queries.GetMyCredits;

/// <summary>Le solde et l'historique des crédits de l'utilisateur connecté (UC-021).</summary>
/// <param name="UserId">Vient d'<c>ICurrentUser</c>, jamais de la requête.</param>
public sealed record GetMyCreditsQuery(Guid UserId) : IQuery<MyCreditsReadModel>;