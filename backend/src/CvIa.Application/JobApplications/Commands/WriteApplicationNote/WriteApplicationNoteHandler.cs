using CvIa.Application.Shared;
using CvIa.Domain.JobApplications;
using CvIa.Domain.JobApplications.Errors;

namespace CvIa.Application.JobApplications.Commands.WriteApplicationNote;

public sealed class WriteApplicationNoteHandler(IJobApplicationRepository applications)
    : ICommandHandler<WriteApplicationNoteCommand, ApplicationChangedResponse>
{
    public async Task<ApplicationChangedResponse> Handle(WriteApplicationNoteCommand command, CancellationToken cancellationToken)
    {
        var application = await applications.FindOfOwner(command.UserId, command.ApplicationId, cancellationToken) ?? throw new ApplicationNotFound();
        application.ThrowIfStale(command.Version);
        application.WriteNote(command.Note);
        await applications.Save(application, cancellationToken);
        return new ApplicationChangedResponse(application.Id, application.Version + 1, application.Stage);
    }
}