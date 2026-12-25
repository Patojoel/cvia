using CvIa.Application.JobAlerts.Ports;
using CvIa.Application.Shared;

namespace CvIa.Application.JobAlerts.Commands.KeepAlertSearch;

/// <summary>UC-103 R3 : garde le résultat d'une recherche, même vide, pour toutes les alertes qui cherchent la même chose.</summary>
public sealed record KeepAlertSearchCommand(AlertSearch Search) : ICommand<KeepAlertSearchResponse>;