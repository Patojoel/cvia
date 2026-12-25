using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.RequestGlobalCvScore;

public sealed class RequestGlobalCvScoreHandler(IGlobalCvRepository globalCvs, CvAssessmentRequests<CvQuality> requests)
    : ICommandHandler<RequestGlobalCvScoreCommand, RequestGlobalCvScoreResponse>
{
    public async Task<RequestGlobalCvScoreResponse> Handle(RequestGlobalCvScoreCommand command, CancellationToken cancellationToken)
    {
        var cv = await globalCvs.FindOfOwner(command.UserId, cancellationToken) ?? throw new GlobalCvNotFound();
        var jobId = await requests.Request(command.UserId, cv.Id, AiJobKinds.CvScoreGlobal, CvSourceHash.OfGlobalCv(cv.Document), cancellationToken);
        return new RequestGlobalCvScoreResponse(cv.Id, jobId);
    }
}