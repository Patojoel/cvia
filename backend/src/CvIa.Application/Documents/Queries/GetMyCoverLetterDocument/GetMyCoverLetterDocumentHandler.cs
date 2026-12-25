using System.Globalization;

using CvIa.Application.Cv;
using CvIa.Application.Cv.Queries.GetMyCoverLetter;
using CvIa.Application.Cv.Queries.GetMyTailoredCv;
using CvIa.Application.Documents.Ports;
using CvIa.Application.Documents.Queries.GetMyCvDocument;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Documents.Queries.GetMyCoverLetterDocument;

/// <summary>
/// UC-062 R6 : une lettre écrite (404 sinon, 422 tant qu'aucun texte n'existe), son en-tête tiré de l'identité du CV adapté et de la
/// fiche de l'offre, la date du jour dans la langue de la lettre.
/// </summary>
public sealed class GetMyCoverLetterDocumentHandler(IQueryDispatcher queries, ICoverLetterRenderer renderer, TimeProvider clock)
    : IQueryHandler<GetMyCoverLetterDocumentQuery, CvFileReadModel>
{
    public async Task<CvFileReadModel> Handle(GetMyCoverLetterDocumentQuery query, CancellationToken cancellationToken)
    {
        var letter = await queries.Send(new GetMyCoverLetterQuery(query.UserId, query.TailoredCvId), cancellationToken);
        var tailored = await queries.Send(new GetMyTailoredCvQuery(query.UserId, query.TailoredCvId), cancellationToken);
        if (letter.Body is not { } body || tailored.Document is not { } document)
        {
            throw new CoverLetterNotReady();
        }

        var sheet = await OfferSheets.SheetOf(queries, query.UserId, tailored.OfferId, cancellationToken);
        var english = letter.Language == "en";
        var identity = document.Identity;
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var date = english
            ? today.ToString("d MMMM yyyy", CultureInfo.GetCultureInfo("en-GB"))
            : $"le {today.ToString("d MMMM yyyy", CultureInfo.GetCultureInfo("fr-FR"))}";
        var dateLine = identity.City.Trim().Length > 0 ? $"{identity.City.Trim()}, {date}" : date;
        var subject = english
            ? $"Subject: application for the {sheet.Title} position"
            : $"Objet : candidature au poste de {sheet.Title}";
        var rendering = new CoverLetterRendering(
            identity.FullName.Trim(),
            new[] { identity.Phone, identity.Email, identity.City }.Select(v => v.Trim()).Where(v => v.Length > 0).ToList(),
            new[] { sheet.Company, sheet.Location }.Select(v => v.Trim()).Where(v => v.Length > 0).ToList(),
            dateLine,
            subject,
            body);
        var name = GetMyCvDocumentHandler.FileName(identity.FullName, english ? "Letter" : "Lettre");
        return query.Kind == CvFileKind.Docx
            ? new CvFileReadModel(await renderer.Word(rendering, cancellationToken), CvFiles.Docx, $"{name}.docx")
            : new CvFileReadModel(await renderer.Pdf(rendering, cancellationToken), CvFiles.Pdf, $"{name}.pdf");
    }
}