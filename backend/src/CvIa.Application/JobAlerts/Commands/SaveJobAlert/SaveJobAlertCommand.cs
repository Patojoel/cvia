using CvIa.Application.Shared;

namespace CvIa.Application.JobAlerts.Commands.SaveJobAlert;

/// <summary>UC-103 : crée une alerte, ou change ses critères. L'id vient du front.</summary>
public sealed record SaveJobAlertCommand(Guid UserId, Guid AlertId, string Job, string Town, string ContractType, string MinLevel)
    : ICommand<SaveJobAlertResponse>;