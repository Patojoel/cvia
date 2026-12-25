namespace CvIa.Application.JobApplications.Queries.GetMyWrittenMessage;

/// <summary>
/// UC-098 : un message écrit. <see cref="Status"/> : <c>writing</c>, <c>ready</c> ou <c>failed</c> (avec <see cref="ErrorCode"/>).
/// <see cref="Subject"/> : vide pour WhatsApp.
/// </summary>
public sealed record WrittenMessageReadModel(Guid Id, Guid OfferId, string Channel, string Status, string? ErrorCode, string? Subject, string? Body);