using CvIa.Application.Shared;
using CvIa.Domain.JobApplications;
using CvIa.Domain.JobApplications.Errors;

namespace CvIa.Application.JobApplications.Commands.RecordApplicationStep;

public sealed class RecordApplicationStepHandler(IJobApplicationRepository applications, TimeProvider clock)
    : ICommandHandler<RecordApplicationStepCommand, ApplicationChangedResponse>
{
    public async Task<ApplicationChangedResponse> Handle(RecordApplicationStepCommand command, CancellationToken cancellationToken)
    {
        var application = await applications.FindOfOwner(command.UserId, command.ApplicationId, cancellationToken) ?? throw new ApplicationNotFound();
        application.Record(ApplicationStep.Create(command.StepId, command.Step, command.OccursAt, clock.GetUtcNow()));
        await applications.Save(application, cancellationToken);
        return new ApplicationChangedResponse(application.Id, application.Version + 1, application.Stage);
    }
}