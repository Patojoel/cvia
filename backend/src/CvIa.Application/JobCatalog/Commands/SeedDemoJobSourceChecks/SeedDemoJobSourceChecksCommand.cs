using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Commands.SeedDemoJobSourceChecks;

/// <summary>Les contrôles des sites de démonstration, posés après leur import.</summary>
public sealed record SeedDemoJobSourceChecksCommand : ICommand<SeedDemoJobSourceChecksResponse>;