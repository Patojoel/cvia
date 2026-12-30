namespace CvIa.Application.Portfolios.Queries.GetMyPortfolio;

/// <summary>
/// UC-101, UC-109 : le portfolio du compte. <see cref="IsSaved"/> : l'apparence a déjà été enregistrée. <see cref="Site"/> : <c>null</c> tant
/// qu'aucune adresse n'a été prise. <see cref="SuggestedAddress"/> : d'après le nom du CV global, vide s'il n'y en a pas d'exploitable.
/// </summary>
public sealed record PortfolioReadModel(
    string Template, string Palette, IReadOnlyList<string> HiddenSections, string Headline, string Intro,
    IReadOnlyList<PortfolioProjectReadModel> Projects, PortfolioSiteReadModel? Site, string SuggestedAddress, bool IsSaved);

/// <summary>Un projet ; <see cref="Images"/> : à lire une par une.</summary>
public sealed record PortfolioProjectReadModel(
    Guid Id, string Title, string Role, string Year, string Place, string Description, IReadOnlyList<string> Links,
    IReadOnlyList<ProjectImageReadModel> Images);

/// <summary>UC-118 R4 : une image et sa taille en pixels, pour lui réserver sa place dans la page.</summary>
public sealed record ProjectImageReadModel(Guid Id, int Width, int Height);

/// <summary>UC-110 : l'adresse gardée par le compte et les réglages du site.</summary>
public sealed record PortfolioSiteReadModel(string Address, bool IsOnline, bool ShowsPhone, bool IsListed);

/// <summary>Ce que la base sait ; <see cref="Style"/> <c>null</c> : jamais enregistré.</summary>
public sealed record MyPortfolioRow(
    string Template, string Headline, string Intro, Domain.Portfolios.PortfolioStyle? Style,
    IReadOnlyList<PortfolioProjectReadModel> Projects, PortfolioSiteReadModel? Site);

public interface IMyPortfolioReader
{
    /// <summary><c>null</c> si le compte n'a ni portfolio ni site.</summary>
    Task<MyPortfolioRow?> Find(Guid userId, CancellationToken cancellationToken);
}