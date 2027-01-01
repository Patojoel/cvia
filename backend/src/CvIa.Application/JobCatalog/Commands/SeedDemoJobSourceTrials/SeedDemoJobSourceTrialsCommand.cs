using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Commands.SeedDemoJobSourceTrials;

/// <summary>Données de démonstration : des essais, une source active et une arrêtée.</summary>
public sealed record SeedDemoJobSourceTrialsCommand : ICommand<SeedDemoJobSourceTrialsResponse>;