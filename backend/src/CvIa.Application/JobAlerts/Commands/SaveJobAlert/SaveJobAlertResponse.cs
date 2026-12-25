namespace CvIa.Application.JobAlerts.Commands.SaveJobAlert;

public sealed record SaveJobAlertResponse(Guid Id, string Job, string Town, string ContractType, string MinLevel);