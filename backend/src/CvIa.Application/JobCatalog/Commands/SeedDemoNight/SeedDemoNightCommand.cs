using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Commands.SeedDemoNight;

/// <summary>Des annonces inventées et une nuit de lecture sur deux sources de démonstration. Jamais en production.</summary>
public sealed record SeedDemoNightCommand : ICommand<SeedDemoNightResponse>;