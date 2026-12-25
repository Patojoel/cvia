using CvIa.Application.Shared;

namespace CvIa.Application.Ai.Commands.FailAiJob;

/// <summary>La tâche a échoué après sa nouvelle tentative : <paramref name="ErrorCode"/> est un code stable, sans donnée personnelle.</summary>
public sealed record FailAiJobCommand(Guid UserId, Guid JobId, string ErrorCode) : ICommand<FailAiJobResponse>, IRetriedOnConcurrencyConflict;