using CvIa.Application.Shared;

namespace CvIa.Application.Billing.Queries.ListMyCreditEntries;

/// <summary>UC-021 R9 : une page de l'historique des crédits, complet.</summary>
/// <param name="UserId">Vient d'<c>ICurrentUser</c>, jamais de la requête.</param>
/// <param name="Page">La page demandée.</param>
public sealed record ListMyCreditEntriesQuery(Guid UserId, PageRequest Page) : IQuery<MyCreditEntriesReadModel>;