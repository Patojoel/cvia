using CvIa.Application.Shared;

namespace CvIa.Application.Identity.Queries.GetMe;

/// <summary>Le profil de l'utilisateur connecté.</summary>
/// <param name="UserId">Vient d'<c>ICurrentUser</c>, jamais de la requête.</param>
public sealed record GetMeQuery(Guid UserId) : IQuery<MeReadModel>;