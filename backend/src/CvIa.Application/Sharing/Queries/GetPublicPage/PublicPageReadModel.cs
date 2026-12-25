using CvIa.Application.Documents.Queries.GetMyCvStyle;
using CvIa.Application.Portfolios.Queries.GetMyPortfolio;
using CvIa.Domain.Cv;

namespace CvIa.Application.Sharing.Queries.GetPublicPage;

/// <summary>
/// UC-100 : ce que voit un visiteur, sans compte. <see cref="Kind"/> : <c>cv</c> (avec <see cref="Cv"/>) ou <c>portfolio</c> (avec
/// <see cref="Portfolio"/>). Aucun identifiant du candidat n'y figure.
/// </summary>
public sealed record PublicPageReadModel(string Kind, string Language, bool HasPhoto, PublicCvReadModel? Cv, PublicPortfolioReadModel? Portfolio);

/// <summary>Le CV tel que le candidat le met en page, sans ses informations privées (<see cref="CvPrivacy.ForPublic"/>).</summary>
public sealed record PublicCvReadModel(CvDocument Document, string Template, string Format, CvStyleReadModel Style);

/// <summary>Le portfolio : l'identité et les compétences viennent du CV global, les projets du portfolio.</summary>
public sealed record PublicPortfolioReadModel(
    string Template, CvIdentity Identity, string Intro, IReadOnlyList<string> Skills, IReadOnlyList<PortfolioProjectReadModel> Projects);