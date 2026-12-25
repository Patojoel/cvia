using CvIa.Application.Documents.Queries.GetMyCvDocument;
using CvIa.Application.Shared;

namespace CvIa.Application.Sharing.Queries.GetPublicFile;

/// <summary>UC-100 : le PDF du CV montré par la page, sans les informations privées. La page d'un portfolio donne le CV global.</summary>
public sealed record GetPublicFileQuery(string Token) : IQuery<CvFileReadModel>;