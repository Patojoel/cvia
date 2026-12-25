using CvIa.Application.JobSearches.Commands.ForgetSearchReasons;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.JobSearches.Subscribers;

/// <summary>UC-037 : un CV global supprimé (<c>cv.global_cv_deleted</c>) emporte ce que les recherches en disaient.</summary>
public sealed class WhenGlobalCvDeleted(ICommandDispatcher commands) : IIntegrationEventConsumer<GlobalCvDeleted>
{
    public string Name => "job_searches.forget_reasons";

    public Task Handle(GlobalCvDeleted integrationEvent, CancellationToken cancellationToken) =>
        commands.Send(new ForgetSearchReasonsCommand(integrationEvent.UserId), cancellationToken);
}