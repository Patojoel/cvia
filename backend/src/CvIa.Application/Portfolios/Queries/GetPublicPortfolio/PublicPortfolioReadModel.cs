using CvIa.Application.Portfolios.Queries.GetMyPortfolio;
using CvIa.Domain.Portfolios;

namespace CvIa.Application.Portfolios.Queries.GetPublicPortfolio;

/// <summary>
/// UC-109, UC-110 : ce que voit un visiteur, sans compte. Aucun identifiant du candidat n'y figure ; une rubrique cachée est vide ;
/// <see cref="IsListed"/> faux demande aux moteurs de recherche de ne pas montrer la page.
/// </summary>
public sealed record PublicPortfolioReadModel(
    string Language, bool HasPhoto, bool IsListed, string Template, string Palette, SiteIdentity Identity, string Headline,
    string Intro, IReadOnlyList<string> Skills, IReadOnlyList<SiteExperience> Experiences, IReadOnlyList<SiteEducation> Educations,
    IReadOnlyList<SiteLink> Links, IReadOnlyList<PortfolioProjectReadModel> Projects);