using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Commands.DiscardJobSource;

/// <summary>UC-119 R7 : écarter une source, avec sa raison.</summary>
public sealed record DiscardJobSourceCommand(Guid AdminId, Guid SourceId, string Reason)
    : ICommand<DiscardJobSourceResponse>, IRetriedOnConcurrencyConflict;