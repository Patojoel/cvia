namespace CvIa.Application.JobApplications.Queries.ListMyApplications;

/// <summary>Port de lecture du suivi (candidatures, envois, étapes, fiches, CV adaptés : SQL pur).</summary>
public interface IMyApplicationsReader
{
    Task<IReadOnlyList<ApplicationToSend>> ToSend(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ApplicationSummaryRow>> Sent(Guid userId, CancellationToken cancellationToken);

    Task<int> CountSince(Guid userId, DateTimeOffset since, CancellationToken cancellationToken);
}

public sealed record ApplicationSummaryRow(
    Guid Id, Guid OfferId, string Title, string Company, string? LastStep, DateTimeOffset? OccursAt, string Channel, int Sends, DateTimeOffset LastSentAt);