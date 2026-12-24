using CvIa.Application.Cv;
using CvIa.Application.Cv.Queries.GetMyGlobalCv;
using CvIa.Application.Cv.Queries.GetMyTailoredCv;
using CvIa.Application.JobOffers.Queries.GetMyJobOfferMatch;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;
using CvIa.Domain.JobApplications;
using CvIa.Domain.JobOffers;

namespace CvIa.Application.JobApplications;

/// <summary>L'offre et le CV d'une candidature, tous deux du même compte (UC-090 R1), et les faits qui composent son message.</summary>
public sealed record ApplicationSource(Guid OfferId, JobOfferSheet Sheet, Guid? TailoredCvId, string CvLanguage, ApplicationFacts Facts)
{
    /// <summary>
    /// Offre absente ou en lecture, CV absent, d'une autre offre ou pas prêt : chaque refus garde son code. Sans <paramref name="tailoredCvId"/> :
    /// le CV global.
    /// </summary>
    public static async Task<ApplicationSource> Load(
        IQueryDispatcher queries, Guid userId, Guid offerId, Guid? tailoredCvId, CancellationToken cancellationToken)
    {
        var sheet = await TailoredCvScores.SheetOf(queries, userId, offerId, cancellationToken);
        if (tailoredCvId is not { } id)
        {
            var global = await queries.Send(new GetMyGlobalCvQuery(userId), cancellationToken);
            return new ApplicationSource(offerId, sheet, null, sheet.Language, FactsOf(sheet, global.Document));
        }

        var tailored = await queries.Send(new GetMyTailoredCvQuery(userId, id), cancellationToken);
        if (tailored.OfferId != offerId)
        {
            throw new TailoredCvNotFound();
        }

        var document = tailored.Document ?? throw new TailoredCvNotReady();
        return new ApplicationSource(offerId, sheet, id, tailored.Language ?? sheet.Language, FactsOf(sheet, document));
    }

    private static ApplicationFacts FactsOf(JobOfferSheet sheet, CvDocument cv)
    {
        var job = cv.Experiences.FirstOrDefault(experience => experience.End.Length == 0) ?? (cv.Experiences.Count > 0 ? cv.Experiences[0] : null);
        return new ApplicationFacts(
            sheet.Language == "en",
            sheet.Title.Trim(),
            cv.Identity.FullName.Trim(),
            cv.Identity.Headline.Trim(),
            cv.Identity.City.Trim(),
            cv.Identity.Phone.Trim(),
            job?.Title.Trim() ?? "",
            job?.Company.Trim() ?? "",
            job is { End.Length: 0 },
            JobOfferMatch.Compute(sheet, GetMyJobOfferMatchHandler.TextOf(cv)).Present);
    }
}