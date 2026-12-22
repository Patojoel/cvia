namespace CvIa.Application.Ai.Queries.GetMyAiJob;

/// <summary>Une tâche lue et sa fin éventuelle (<paramref name="Outcome"/> : succeeded, failed, ou <c>null</c>).</summary>
public sealed record MyAiJobRow(Guid Id, string Kind, string? Outcome, string? ErrorCode);

public interface IMyAiJobReader
{
    /// <summary>La tâche, seulement si elle appartient à ce compte ; sinon <c>null</c>.</summary>
    Task<MyAiJobRow?> Find(Guid userId, Guid jobId, CancellationToken cancellationToken);
}