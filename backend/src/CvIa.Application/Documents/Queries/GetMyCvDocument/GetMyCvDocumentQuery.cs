using CvIa.Application.Shared;

namespace CvIa.Application.Documents.Queries.GetMyCvDocument;

public enum CvFileKind
{
    Pdf,
    Docx,
    Preview,
}

/// <summary>
/// UC-041 à UC-043 : le CV global mis en page, en PDF, en Word, ou en aperçu PNG. Gratuit (R5). Avec <paramref name="TailoredCvId"/> :
/// un CV adapté prêt (UC-060 R8), mis en page de la même façon.
/// </summary>
public sealed record GetMyCvDocumentQuery(
    Guid UserId, CvFileKind Kind, string Template, string Format, bool ShowPhoto, string Language, Guid? TailoredCvId = null,
    CvPublicView? Public = null)
    : IQuery<CvFileReadModel>;

/// <summary>UC-100 R3 : le fichier part chez un inconnu, sans les informations privées ; le téléphone seulement si le candidat le montre.</summary>
public sealed record CvPublicView(bool ShowsPhone);