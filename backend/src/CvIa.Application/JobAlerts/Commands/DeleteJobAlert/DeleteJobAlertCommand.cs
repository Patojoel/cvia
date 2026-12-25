using CvIa.Application.Shared;

namespace CvIa.Application.JobAlerts.Commands.DeleteJobAlert;

public sealed record DeleteJobAlertCommand(Guid UserId, Guid AlertId) : ICommand<DeleteJobAlertResponse>;