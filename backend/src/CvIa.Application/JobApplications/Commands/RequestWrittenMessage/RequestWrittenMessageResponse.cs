namespace CvIa.Application.JobApplications.Commands.RequestWrittenMessage;

/// <summary>L'écriture lancée : à suivre par <c>GET /me/written-messages/{id}</c>.</summary>
public sealed record RequestWrittenMessageResponse(Guid MessageId, Guid JobId, int Credits);