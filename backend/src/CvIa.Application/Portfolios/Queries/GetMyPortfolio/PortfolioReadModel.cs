namespace CvIa.Application.Portfolios.Queries.GetMyPortfolio;

/// <summary>UC-101 : le portfolio du compte ; vide, avec le modèle général, s'il n'a rien enregistré (<see cref="IsSaved"/> faux).</summary>
public sealed record PortfolioReadModel(string Template, string Intro, IReadOnlyList<PortfolioProjectReadModel> Projects, bool IsSaved);

/// <summary>Un projet ; <see cref="ImageIds"/> : ses images, à lire une par une.</summary>
public sealed record PortfolioProjectReadModel(
    Guid Id, string Title, string Role, string Description, IReadOnlyList<string> Links, IReadOnlyList<Guid> ImageIds);

public interface IMyPortfolioReader
{
    Task<PortfolioReadModel?> Find(Guid userId, CancellationToken cancellationToken);
}