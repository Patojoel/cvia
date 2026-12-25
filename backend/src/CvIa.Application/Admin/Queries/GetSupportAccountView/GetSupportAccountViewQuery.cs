using CvIa.Application.Shared;

namespace CvIa.Application.Admin.Queries.GetSupportAccountView;

/// <summary>UC-075 : la fiche de support d'un compte. Envoyée par <c>OpenSupportAccountView</c> seulement, qui l'inscrit au journal.</summary>
/// <param name="AccountId">Le compte regardé.</param>
/// <param name="Language">La langue de l'admin (<c>fr</c> ou <c>en</c>), pour le nom des packs.</param>
public sealed record GetSupportAccountViewQuery(Guid AccountId, string Language) : IQuery<SupportAccountViewReadModel>;