using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.RequestTailoredCvScore;

public sealed class RequestTailoredCvScoreHandler(ITailoredCvRepository tailoredCvs, CvAssessmentRequests<TailoredCvScore> requests, IQueryDispatcher queries)
    : ICommandHandler<RequestTailoredCvScoreCommand, RequestTailoredCvScoreResponse>
{
    public async Task<RequestTailoredCvScoreResponse> Handle(RequestTailoredCvScoreCommand command, CancellationToken cancellationToken)
    {
        var cv = await tailoredCvs.FindOfOwner(command.UserId, command.TailoredCvId, cancellationToken) ?? throw new TailoredCvNotFound();
        var document = cv.Content?.Document ?? throw new TailoredCvNotReady();
        var sheet = await OfferSheets.SheetOf(queries, command.UserId, cv.OfferId, cancellationToken);
        var jobId = await requests.Request(
            command.UserId, cv.Id, AiJobKinds.CvScoreTailored, CvSourceHash.OfTailoredCv(sheet, document), cancellationToken);
        return new RequestTailoredCvScoreResponse(cv.Id, jobId);
    }
}