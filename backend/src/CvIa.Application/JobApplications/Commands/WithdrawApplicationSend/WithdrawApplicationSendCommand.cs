using CvIa.Application.Shared;

namespace CvIa.Application.JobApplications.Commands.WithdrawApplicationSend;

/// <summary>Étape interne de UC-090 R8 (jamais une route) : l'e-mail n'est pas parti.</summary>
public sealed record WithdrawApplicationSendCommand(Guid UserId, Guid ApplicationId, Guid SendId, bool MayHaveLeft)
    : ICommand<ApplicationSentResponse>, IRetriedOnConcurrencyConflict;