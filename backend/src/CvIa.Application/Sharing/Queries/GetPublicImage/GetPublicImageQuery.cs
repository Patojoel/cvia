using CvIa.Application.Portfolios.Queries.GetMyPortfolioImage;
using CvIa.Application.Shared;

namespace CvIa.Application.Sharing.Queries.GetPublicImage;

/// <summary>UC-101 : une image d'un projet, par le lien public du portfolio seulement.</summary>
public sealed record GetPublicImageQuery(string Token, Guid ImageId) : IQuery<PortfolioImageReadModel>;