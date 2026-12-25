using CvIa.Application.Shared;
using CvIa.Domain.JobApplications;

namespace CvIa.Application.JobApplications.Commands.SaveWrittenMessage;

/// <summary>Le résultat de la tâche <c>application.message</c>, déjà vérifié.</summary>
public sealed record SaveWrittenMessageCommand(Guid UserId, Guid MessageId, Guid JobId, ApplicationMessage Message)
    : ICommand<SaveWrittenMessageResponse>, IRetriedOnConcurrencyConflict;