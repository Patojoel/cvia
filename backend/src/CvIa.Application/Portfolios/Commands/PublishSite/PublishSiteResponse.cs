namespace CvIa.Application.Portfolios.Commands.PublishSite;

/// <summary>UC-110 : le site mis en ligne, à l'adresse <see cref="Address"/>.</summary>
public sealed record PublishSiteResponse(string Address, bool IsOnline);