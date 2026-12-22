using CvIa.Application.Shared;

namespace CvIa.Application.Documents.Queries.GetMyCvDocument;

public enum CvFileKind
{
    Pdf,
    Docx,
    Preview,
}

/// <summary>UC-041 à UC-043 : le CV global mis en page, en PDF, en Word, ou en aperçu PNG. Gratuit (R5).</summary>
public sealed record GetMyCvDocumentQuery(Guid UserId, CvFileKind Kind, string Template, string Format, bool ShowPhoto, string Language)
    : IQuery<CvFileReadModel>;