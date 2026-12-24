using CvIa.Application.Shared;

namespace CvIa.Application.JobApplications.Commands.RecordApplicationSend;

/// <summary>Étape interne de UC-090 (jamais une route) : l'offre et le CV sont déjà vérifiés.</summary>
public sealed record RecordApplicationSendCommand(
    Guid UserId, Guid ApplicationId, Guid SendId, Guid OfferId, Guid? TailoredCvId, ApplicationContent Content)
    : ICommand<ApplicationSendRecorded>;