namespace CvIa.Application.JobApplications.Queries.GetMyWrittenMessage;

/// <summary>Un message et la fin de sa tâche (<see cref="Outcome"/> <c>null</c> : en cours).</summary>
public sealed record WrittenMessageRow(Guid Id, Guid OfferId, string Channel, string? Subject, string? Body, string? Outcome, string? ErrorCode);

public interface IMyWrittenMessagesReader
{
    Task<WrittenMessageRow?> Find(Guid userId, Guid messageId, CancellationToken cancellationToken);

    /// <summary>Le dernier message prêt de chaque canal pour cette offre.</summary>
    Task<IReadOnlyList<WrittenMessageRow>> LatestReady(Guid userId, Guid offerId, CancellationToken cancellationToken);
}