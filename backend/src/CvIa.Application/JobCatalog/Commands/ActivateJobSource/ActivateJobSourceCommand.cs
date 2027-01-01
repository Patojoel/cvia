using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Commands.ActivateJobSource;

/// <summary>UC-119 R11 : activer une source.</summary>
public sealed record ActivateJobSourceCommand(Guid AdminId, Guid SourceId)
    : ICommand<ActivateJobSourceResponse>, IRetriedOnConcurrencyConflict;