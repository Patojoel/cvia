using CvIa.Application.Cv.Queries.GetMyGlobalCv;
using CvIa.Application.JobOffers.Queries.GetMyJobOffer;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobOffers.Errors;

namespace CvIa.Application.JobOffers.Queries.GetMyJobOfferMatch;

/// <summary>
/// UC-054 : lit l'offre (404 si absente ou d'un autre compte, 422 si encore en lecture) et le CV global par la query du module Cv
/// (404 <c>GLOBAL_CV_NOT_FOUND</c> sans CV, R3), puis calcule le score à chaque lecture : il suit donc la fiche corrigée et le CV du moment (R2).
/// </summary>
public sealed class GetMyJobOfferMatchHandler(IMyJobOfferReader offers, IQueryDispatcher queries)
    : IQueryHandler<GetMyJobOfferMatchQuery, JobOfferMatchResult>
{
    public async Task<JobOfferMatchResult> Handle(GetMyJobOfferMatchQuery query, CancellationToken cancellationToken)
    {
        var offer = await offers.Find(query.UserId, query.OfferId, cancellationToken) ?? throw new JobOfferNotFound();
        var sheet = offer.Sheet ?? throw new JobOfferNotReady();
        var cv = await queries.Send(new GetMyGlobalCvQuery(query.UserId), cancellationToken);
        return JobOfferMatch.Compute(sheet, TextOf(cv.Document));
    }

    /// <summary>Tout le texte du CV où une compétence peut apparaître.</summary>
    public static string TextOf(CvDocument cv) => string.Join(' ', new[]
        {
            cv.Identity.Headline, cv.Summary, string.Join(' ', cv.Skills), string.Join(' ', cv.Interests),
        }
        .Concat(cv.Experiences.SelectMany(e => e.Missions.Prepend(e.Title)))
        .Concat(cv.Educations.Select(e => e.Degree))
        .Concat(cv.Languages.Select(l => l.Name))
        .Concat(cv.Projects.SelectMany(p => new[] { p.Name, p.Description }))
        .Concat(cv.Volunteering.SelectMany(v => new[] { v.Role, v.Description })));
}