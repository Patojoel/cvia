using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Commands.ImportJobSources;

/// <summary>UC-119 R2 : importer la liste des sources d'un pays.</summary>
public sealed record ImportJobSourcesCommand(Guid ActorId, string CountryCode, byte[] Content, bool IsCountryConfirmed)
    : ICommand<ImportJobSourcesResponse>;