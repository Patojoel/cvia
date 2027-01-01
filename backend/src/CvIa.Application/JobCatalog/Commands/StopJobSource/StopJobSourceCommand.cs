using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Commands.StopJobSource;

/// <summary>UC-119 R13 : arrêter la lecture d'une source.</summary>
public sealed record StopJobSourceCommand(Guid AdminId, Guid SourceId, string? Reason)
    : ICommand<StopJobSourceResponse>, IRetriedOnConcurrencyConflict;