using CvIa.Application.Shared;
using CvIa.Domain.JobApplications;
using CvIa.Domain.JobApplications.Errors;

namespace CvIa.Application.JobApplications.Commands.DeleteApplication;

public sealed class DeleteApplicationHandler(IJobApplicationRepository applications)
    : ICommandHandler<DeleteApplicationCommand, DeleteApplicationResponse>
{
    public async Task<DeleteApplicationResponse> Handle(DeleteApplicationCommand command, CancellationToken cancellationToken)
    {
        var application = await applications.FindOfOwner(command.UserId, command.ApplicationId, cancellationToken) ?? throw new ApplicationNotFound();
        await applications.Delete(application, cancellationToken);
        return new DeleteApplicationResponse(application.Id);
    }
}