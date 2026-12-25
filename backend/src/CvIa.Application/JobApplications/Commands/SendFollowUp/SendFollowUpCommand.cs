using CvIa.Application.Shared;

namespace CvIa.Application.JobApplications.Commands.SendFollowUp;

/// <summary>UC-092 : noter la relance que le candidat vient d'envoyer lui-même. L'id de l'envoi vient du front.</summary>
public sealed record SendFollowUpCommand(Guid UserId, Guid ApplicationId, Guid SendId, ApplicationContent Content)
    : ICommand<ApplicationSentResponse>;