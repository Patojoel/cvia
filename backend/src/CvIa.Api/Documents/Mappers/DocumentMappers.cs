using CvIa.Api.Documents.Requests;
using CvIa.Application.Documents.Commands.SaveCvLayout;
using CvIa.Application.Documents.Commands.SaveCvStyle;
using CvIa.Application.Documents.Queries.GetMyCvDocument;
using CvIa.Application.Shared;

namespace CvIa.Api.Documents.Mappers;

internal static class DocumentMappers
{
    public static SaveCvLayoutCommand ToCommand(SaveCvLayoutRequest body, ICurrentUser user) =>
        new(user.UserId, body.Template, body.Format, body.ShowPhoto);

    public static SaveCvStyleCommand ToCommand(SaveCvStyleRequest body, ICurrentUser user) =>
        new(user.UserId, body.Font, body.TextSize, body.Spacing, body.PhotoShape, body.Accent, body.TextColor, body.Background);

    public static GetMyCvDocumentQuery ToQuery(CvFileKind kind, CvDocumentRequest query, ICurrentUser user, Guid? tailoredCvId = null) =>
        new(user.UserId, kind, query.Template, query.Format, query.ShowPhoto, query.Language, tailoredCvId);
}