using CvIa.Application.Cv;
using CvIa.Application.Cv.Queries.GetMyGlobalCv;
using CvIa.Application.Cv.Queries.GetMyTailoredCv;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;
using CvIa.Domain.JobApplications;
using CvIa.Domain.JobOffers;

namespace CvIa.Application.JobApplications;

/// <summary>L'offre et le CV d'une candidature, tous deux du même compte (UC-090 R1), et les faits qui composent son message.</summary>
public sealed record ApplicationSource(Guid OfferId, JobOfferSheet Sheet, Guid? TailoredCvId, string CvLanguage, CvDocument Cv, ApplicationFacts Facts)
{
    /// <summary>
    /// Offre absente ou en lecture, CV absent, d'une autre offre ou pas prêt : chaque refus garde son code. Sans <paramref name="tailoredCvId"/> :
    /// le CV global.
    /// </summary>
    public static async Task<ApplicationSource> Load(
        IQueryDispatcher queries, Guid userId, Guid offerId, Guid? tailoredCvId, CancellationToken cancellationToken)
    {
        var sheet = await OfferSheets.SheetOf(queries, userId, offerId, cancellationToken);
        if (tailoredCvId is not { } id)
        {
            var global = await queries.Send(new GetMyGlobalCvQuery(userId), cancellationToken);
            return new ApplicationSource(offerId, sheet, null, sheet.Language, global.Document, FactsOf(sheet, global.Document));
        }

        var tailored = await queries.Send(new GetMyTailoredCvQuery(userId, id), cancellationToken);
        if (tailored.OfferId != offerId)
        {
            throw new TailoredCvNotFound();
        }

        var document = tailored.Document ?? throw new TailoredCvNotReady();
        return new ApplicationSource(offerId, sheet, id, tailored.Language ?? sheet.Language, document, FactsOf(sheet, document));
    }

    private static ApplicationFacts FactsOf(JobOfferSheet sheet, CvDocument cv)
    {
        var text = CvWords.TextOf(cv);
        var job = cv.Experiences.FirstOrDefault(experience => experience.End.Length == 0) ?? (cv.Experiences.Count > 0 ? cv.Experiences[0] : null);
        return new ApplicationFacts(
            sheet.Language == "en",
            sheet.Title,
            cv.Identity.FullName,
            cv.Identity.Headline,
            cv.Identity.City,
            cv.Identity.Phone,
            job?.Title ?? "",
            job?.Company ?? "",
            job is { End.Length: 0 },
            sheet.Skills.Where(skill => CvWords.Says(text, skill)).ToList()).Clean();
    }
}