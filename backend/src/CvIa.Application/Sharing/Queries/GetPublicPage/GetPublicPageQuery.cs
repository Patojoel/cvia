using CvIa.Application.Shared;

namespace CvIa.Application.Sharing.Queries.GetPublicPage;

public sealed record GetPublicPageQuery(string Token) : IQuery<PublicPageReadModel>;