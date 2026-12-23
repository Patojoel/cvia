using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.DeleteTailoredCv;

/// <summary>
/// UC-061 : suppression définitive. Pendant la génération, refus (422 <c>TAILORED_CV_NOT_READY</c>) : sinon la tâche échouerait et rendrait
/// des crédits pour un travail fait (UC-063 : le CV global composé resterait gratuit).
/// </summary>
public sealed class DeleteTailoredCvHandler(ITailoredCvRepository tailoredCvs, IAiJobRepository jobs)
    : ICommandHandler<DeleteTailoredCvCommand, DeleteTailoredCvResponse>
{
    public async Task<DeleteTailoredCvResponse> Handle(DeleteTailoredCvCommand command, CancellationToken cancellationToken)
    {
        var cv = await tailoredCvs.FindOfOwner(command.UserId, command.TailoredCvId, cancellationToken) ?? throw new TailoredCvNotFound();
        if (cv.Content is null && cv.JobId is { } jobId
            && (await jobs.Find(command.UserId, jobId, cancellationToken))?.Status == AiJobStatus.Pending)
        {
            throw new TailoredCvNotReady();
        }

        await tailoredCvs.Delete(cv, cancellationToken);
        return new DeleteTailoredCvResponse(cv.Id);
    }
}