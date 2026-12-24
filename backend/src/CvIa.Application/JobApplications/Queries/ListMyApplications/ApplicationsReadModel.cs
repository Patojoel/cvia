namespace CvIa.Application.JobApplications.Queries.ListMyApplications;

/// <summary>
/// UC-091 : <see cref="ToSend"/>, les CV adaptés prêts sans candidature (R1), et <see cref="Sent"/>, les candidatures, la dernière envoyée en
/// haut. <see cref="SentThisMonth"/> : celles nées ce mois-ci (UTC).
/// </summary>
public sealed record ApplicationsReadModel(
    int SentThisMonth, IReadOnlyList<ApplicationToSend> ToSend, IReadOnlyList<ApplicationSummary> Sent);

public sealed record ApplicationToSend(Guid OfferId, Guid TailoredCvId, string Title, string Company, DateOnly? Deadline, DateTimeOffset ReadyAt);

/// <summary>Une carte du suivi.</summary>
public sealed record ApplicationSummary(
    Guid Id,
    Guid OfferId,
    string Title,
    string Company,
    string Stage,
    DateTimeOffset? InterviewAt,
    string Channel,
    int Sends,
    DateTimeOffset LastSentAt,
    bool IsFollowUpDue);