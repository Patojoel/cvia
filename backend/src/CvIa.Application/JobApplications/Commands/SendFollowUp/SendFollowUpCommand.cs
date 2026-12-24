using CvIa.Application.Shared;

namespace CvIa.Application.JobApplications.Commands.SendFollowUp;

/// <summary>UC-092 : relancer l'employeur, le CV de nouveau joint. L'id de l'envoi vient du front.</summary>
public sealed record SendFollowUpCommand(Guid UserId, Guid ApplicationId, Guid SendId, ApplicationContent Content)
    : ICommand<ApplicationSentResponse>, ICommandInSteps;