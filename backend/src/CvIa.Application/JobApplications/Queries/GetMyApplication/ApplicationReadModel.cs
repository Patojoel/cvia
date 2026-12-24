namespace CvIa.Application.JobApplications.Queries.GetMyApplication;

/// <summary>
/// Une candidature. <see cref="Stage"/> : <c>sent</c>, <c>interview</c> (avec <see cref="InterviewAt"/>), <c>refused</c> ou <c>accepted</c>.
/// <see cref="TailoredCvId"/> est <c>null</c> pour le CV global, ou si le CV adapté a été supprimé depuis. Envois et étapes du plus ancien au
/// plus récent.
/// </summary>
public sealed record ApplicationReadModel(
    Guid Id,
    Guid OfferId,
    Guid? TailoredCvId,
    string Title,
    string Company,
    string Location,
    DateOnly? Deadline,
    string Stage,
    DateTimeOffset? InterviewAt,
    bool IsFollowUpDue,
    bool CanFollowUp,
    string Note,
    int Version,
    IReadOnlyList<ApplicationSendReadModel> Sends,
    IReadOnlyList<ApplicationStepReadModel> Steps);

public sealed record ApplicationSendReadModel(Guid Id, string Channel, string Recipient, string Subject, string Body, DateTimeOffset SentAt);

public sealed record ApplicationStepReadModel(Guid Id, string Step, DateTimeOffset? OccursAt, DateTimeOffset RecordedAt);