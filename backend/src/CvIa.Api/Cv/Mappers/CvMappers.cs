using CvIa.Api.Cv.Requests;
using CvIa.Application.Cv.Commands.ChooseCvPhoto;
using CvIa.Application.Cv.Commands.ConfirmCvImport;
using CvIa.Application.Cv.Commands.CreateGlobalCv;
using CvIa.Application.Cv.Commands.EditGlobalCv;
using CvIa.Application.Cv.Commands.RequestCvImprovement;
using CvIa.Application.Cv.Commands.RequestPhotoRetouch;
using CvIa.Application.Cv.Commands.RewriteText;
using CvIa.Application.Cv.Commands.SaveCvDraft;
using CvIa.Application.Cv.Commands.SuggestJobChoices;
using CvIa.Application.Cv.Ports;
using CvIa.Application.Cv.Queries.GetMyCvPhoto;
using CvIa.Application.Cv.Queries.GetMyCvPhotoImage;
using CvIa.Application.Shared;

namespace CvIa.Api.Cv.Mappers;

internal static class CvMappers
{
    public static SaveCvDraftCommand ToCommand(SaveCvDraftRequest body, ICurrentUser user) => new(user.UserId, body.Document, body.Step);

    public static CreateGlobalCvCommand ToCommand(CreateGlobalCvRequest body, ICurrentUser user) => new(user.UserId, body.Id, body.Document);

    public static EditGlobalCvCommand ToCommand(EditGlobalCvRequest body, ICurrentUser user) => new(user.UserId, body.Document, body.Version);

    public static ConfirmCvImportCommand ToCommand(Guid importId, ConfirmCvImportRequest body, ICurrentUser user) =>
        new(user.UserId, importId, body.Document);

    // La validation de la requête n'a laissé passer que les deux genres connus.
    public static SuggestJobChoicesCommand ToCommand(SuggestJobChoicesRequest body, ICurrentUser user) =>
        new(user.UserId, body.Title, body.Language);

    public static RewriteTextCommand ToCommand(RewriteTextRequest body, ICurrentUser user) =>
        new(user.UserId, body.Text, body.Kind == "summary" ? RewriteKind.Summary : RewriteKind.Missions, body.Language);

    public static ChooseCvPhotoCommand ToCommand(ChooseCvPhotoRequest body, ICurrentUser user) => new(user.UserId, body.Retouched);

    public static RequestPhotoRetouchCommand ToCommand(RequestPhotoRetouchRequest body, string idempotencyKey, ICurrentUser user) =>
        new(user.UserId, idempotencyKey, body.Attire);

    public static RequestCvImprovementCommand ToCommand(RequestCvImprovementRequest body, string idempotencyKey, ICurrentUser user) =>
        new(user.UserId, idempotencyKey, body.Sections, body.Tone, body.Instruction, body.Language, body.TailoredCvId);

    /// <summary>current, original ou retouched ; la contrainte de la route n'en laisse passer aucun autre.</summary>
    public static GetMyCvPhotoImageQuery ToPhotoQuery(string variant, ICurrentUser user) =>
        new(user.UserId, variant switch
        {
            "original" => CvPhotoVariant.Original,
            "retouched" => CvPhotoVariant.Retouched,
            _ => CvPhotoVariant.Current,
        });
}