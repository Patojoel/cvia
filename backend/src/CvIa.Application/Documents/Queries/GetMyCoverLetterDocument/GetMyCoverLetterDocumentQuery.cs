using CvIa.Application.Documents.Queries.GetMyCvDocument;
using CvIa.Application.Shared;

namespace CvIa.Application.Documents.Queries.GetMyCoverLetterDocument;

/// <summary>UC-062 R6 : la lettre d'un CV adapté, en PDF ou en Word, gratuite. <paramref name="Kind"/> : PDF ou Word seulement.</summary>
public sealed record GetMyCoverLetterDocumentQuery(Guid UserId, Guid TailoredCvId, CvFileKind Kind) : IQuery<CvFileReadModel>;