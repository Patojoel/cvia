using CvIa.Application.Cv.Queries.GetMyCvPhoto;
using CvIa.Application.Shared;

namespace CvIa.Application.Portfolios.Queries.GetPublicPortfolioPhoto;

/// <summary>UC-110 : la photo du candidat, si son site la montre.</summary>
public sealed record GetPublicPortfolioPhotoQuery(string Address) : IQuery<PublicPortfolioPhoto>;

public sealed record PublicPortfolioPhoto(CvPhotoImage Image, bool IsListed);