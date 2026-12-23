using CvIa.Api.Documents.Mappers;
using CvIa.Api.Documents.Requests;
using CvIa.Api.Shared.RateLimiting;
using CvIa.Application.Documents.Commands.SaveCvLayout;
using CvIa.Application.Documents.Commands.SaveCvStyle;
using CvIa.Application.Documents.Queries.GetMyCoverLetterDocument;
using CvIa.Application.Documents.Queries.GetMyCvDocument;
using CvIa.Application.Documents.Queries.GetMyCvLayout;
using CvIa.Application.Documents.Queries.GetMyCvStyle;
using CvIa.Application.Shared;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CvIa.Api.Documents;

public static class DocumentsEndpoints
{
    public static IEndpointRouteBuilder MapDocuments(this IEndpointRouteBuilder api)
    {
        var cv = api.MapGroup("/me/cv").WithTags("Documents").RequireAuthorization();

        // UC-041, UC-045 : sans choix enregistré, le premier modèle du pays et le format du pays.
        cv.MapGet("/layout", (ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMyCvLayoutQuery(user.UserId), ct))
            .WithName("GetMyCvLayout")
            .WithSummary("Lire le modèle et le format choisis, et ceux proposés dans le pays du compte")
            .Produces<CvLayoutReadModel>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        cv.MapPut("/layout", (SaveCvLayoutRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(DocumentMappers.ToCommand(body, user), ct))
            .WithName("SaveCvLayout")
            .WithSummary("Mémoriser le modèle, le format et l'affichage de la photo (gratuit)")
            .Produces<SaveCvLayoutResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        // UC-048 : sans choix enregistré, les réglages des modèles.
        cv.MapGet("/style", (ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMyCvStyleQuery(user.UserId), ct))
            .WithName("GetMyCvStyle")
            .WithSummary("Lire l'apparence choisie du CV (couleurs, police, taille, espacement, photo)")
            .Produces<CvStyleReadModel>();

        cv.MapPut("/style", (SaveCvStyleRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(DocumentMappers.ToCommand(body, user), ct))
            .WithName("SaveCvStyle")
            .WithSummary("Mémoriser l'apparence du CV (gratuit) ; une couleur illisible sur le fond est refusée")
            .Produces<SaveCvStyleResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        // UC-041 : l'aperçu de la première page, en PNG.
        cv.MapGet("/preview", ([AsParameters] CvDocumentRequest query, HttpResponse response, ICurrentUser user, IQueryDispatcher queries,
                CancellationToken ct) => File(CvFileKind.Preview, query, response, user, queries, attachment: false, ct))
            .RequireRateLimiting(RateLimitPolicies.DocumentsPerUser)
            .WithName("GetMyCvPreview")
            .WithSummary("Voir l'aperçu de la première page du CV global mis en page")
            .Produces<FileContentHttpResult>(StatusCodes.Status200OK, "image/png")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        // UC-042 : PDF, gratuit (R5).
        cv.MapGet("/document.pdf", ([AsParameters] CvDocumentRequest query, HttpResponse response, ICurrentUser user, IQueryDispatcher queries,
                CancellationToken ct) => File(CvFileKind.Pdf, query, response, user, queries, attachment: true, ct))
            .RequireRateLimiting(RateLimitPolicies.DocumentsPerUser)
            .WithName("DownloadMyCvPdf")
            .WithSummary("Télécharger le CV global en PDF (gratuit)")
            .Produces<FileContentHttpResult>(StatusCodes.Status200OK, "application/pdf")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        // UC-043 : Word simple, sans photo, gratuit (R5).
        cv.MapGet("/document.docx", ([AsParameters] CvDocumentRequest query, HttpResponse response, ICurrentUser user, IQueryDispatcher queries,
                CancellationToken ct) => File(CvFileKind.Docx, query, response, user, queries, attachment: true, ct))
            .RequireRateLimiting(RateLimitPolicies.DocumentsPerUser)
            .WithName("DownloadMyCvWord")
            .WithSummary("Télécharger le CV global en Word (gratuit)")
            .Produces<FileContentHttpResult>(
                StatusCodes.Status200OK, "application/vnd.openxmlformats-officedocument.wordprocessingml.document")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        MapTailoredCvFiles(api);
        return api;
    }

    /// <summary>UC-060 R8 : un CV adapté prêt se télécharge sans limite et gratuitement, avec la mise en page choisie.</summary>
    private static void MapTailoredCvFiles(IEndpointRouteBuilder api)
    {
        var tailored = api.MapGroup("/me/tailored-cvs/{tailoredCvId:guid}").WithTags("Documents").RequireAuthorization()
            .RequireRateLimiting(RateLimitPolicies.DocumentsPerUser);

        tailored.MapGet("/preview", (Guid tailoredCvId, [AsParameters] CvDocumentRequest query, HttpResponse response, ICurrentUser user,
                IQueryDispatcher queries, CancellationToken ct) =>
                File(CvFileKind.Preview, query, response, user, queries, attachment: false, ct, tailoredCvId))
            .WithName("GetMyTailoredCvPreview")
            .WithSummary("Voir l'aperçu de la première page d'un CV adapté")
            .Produces<FileContentHttpResult>(StatusCodes.Status200OK, "image/png")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        tailored.MapGet("/document.pdf", (Guid tailoredCvId, [AsParameters] CvDocumentRequest query, HttpResponse response,
                ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                File(CvFileKind.Pdf, query, response, user, queries, attachment: true, ct, tailoredCvId))
            .WithName("DownloadMyTailoredCvPdf")
            .WithSummary("Télécharger un CV adapté en PDF (gratuit)")
            .Produces<FileContentHttpResult>(StatusCodes.Status200OK, "application/pdf")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        tailored.MapGet("/document.docx", (Guid tailoredCvId, [AsParameters] CvDocumentRequest query, HttpResponse response,
                ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                File(CvFileKind.Docx, query, response, user, queries, attachment: true, ct, tailoredCvId))
            .WithName("DownloadMyTailoredCvWord")
            .WithSummary("Télécharger un CV adapté en Word (gratuit)")
            .Produces<FileContentHttpResult>(
                StatusCodes.Status200OK, "application/vnd.openxmlformats-officedocument.wordprocessingml.document")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        // UC-062 R6 : la lettre en PDF ou en Word, gratuite.
        tailored.MapGet("/letter/document.pdf", (Guid tailoredCvId, HttpResponse response, ICurrentUser user, IQueryDispatcher queries,
                CancellationToken ct) => LetterFile(CvFileKind.Pdf, tailoredCvId, response, user, queries, ct))
            .WithName("DownloadMyCoverLetterPdf")
            .WithSummary("Télécharger la lettre d'un CV adapté en PDF (gratuit)")
            .Produces<FileContentHttpResult>(StatusCodes.Status200OK, "application/pdf")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        tailored.MapGet("/letter/document.docx", (Guid tailoredCvId, HttpResponse response, ICurrentUser user, IQueryDispatcher queries,
                CancellationToken ct) => LetterFile(CvFileKind.Docx, tailoredCvId, response, user, queries, ct))
            .WithName("DownloadMyCoverLetterWord")
            .WithSummary("Télécharger la lettre d'un CV adapté en Word (gratuit)")
            .Produces<FileContentHttpResult>(
                StatusCodes.Status200OK, "application/vnd.openxmlformats-officedocument.wordprocessingml.document")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
    }

    private static async Task<FileContentHttpResult> LetterFile(
        CvFileKind kind, Guid tailoredCvId, HttpResponse response, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct)
    {
        var file = await queries.Send(new GetMyCoverLetterDocumentQuery(user.UserId, tailoredCvId, kind), ct);
        response.Headers.CacheControl = "private, no-store";
        return TypedResults.File(file.Content, file.ContentType, file.FileName);
    }

    private static async Task<FileContentHttpResult> File(
        CvFileKind kind, CvDocumentRequest query, HttpResponse response, ICurrentUser user, IQueryDispatcher queries,
        bool attachment, CancellationToken ct, Guid? tailoredCvId = null)
    {
        var file = await queries.Send(DocumentMappers.ToQuery(kind, query, user, tailoredCvId), ct);
        response.Headers.CacheControl = "private, no-store";
        return TypedResults.File(file.Content, file.ContentType, attachment ? file.FileName : null);
    }
}