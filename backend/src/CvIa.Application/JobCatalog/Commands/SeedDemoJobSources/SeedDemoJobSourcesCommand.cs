using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Commands.SeedDemoJobSources;

/// <summary>Données de démonstration, posées par l'exploitant hors production.</summary>
public sealed record SeedDemoJobSourcesCommand : ICommand<SeedDemoJobSourcesResponse>;