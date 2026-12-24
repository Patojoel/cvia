using CvIa.Application.Shared;

namespace CvIa.Application.JobApplications.Commands.RecordFollowUp;

/// <summary>Étape interne de UC-092 (jamais une route).</summary>
public sealed record RecordFollowUpCommand(Guid UserId, Guid ApplicationId, Guid SendId, ApplicationContent Content)
    : ICommand<ApplicationSendRecorded>;