using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Commands.RequestJobSourceTrial;

/// <summary>UC-119 R10 : demander l'essai d'une source.</summary>
public sealed record RequestJobSourceTrialCommand(Guid AdminId, Guid SourceId, string IdempotencyKey)
    : ICommand<RequestJobSourceTrialResponse>, IRetriedOnConcurrencyConflict;