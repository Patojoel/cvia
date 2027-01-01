using CvIa.Application.Shared;

namespace CvIa.Application.JobSearches.Commands.SeedDemoObtained;

/// <summary>Quelques annonces obtenues et des recherches sans résultat pour le compte de démonstration. Jamais en production.</summary>
public sealed record SeedDemoObtainedCommand(Guid UserId) : ICommand<SeedDemoObtainedResponse>;