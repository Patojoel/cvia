using CvIa.Application.Shared;

namespace CvIa.Application.JobApplications.Commands.RequestWrittenMessage;

/// <summary>
/// UC-098 : faire écrire le message d'une candidature, pour 1 crédit. Sans <paramref name="TailoredCvId"/> : à partir du CV global. L'id du
/// message vient du front ; <paramref name="Channel"/> : email ou whatsapp ; <paramref name="Tone"/> : les tons de la lettre.
/// </summary>
public sealed record RequestWrittenMessageCommand(
    Guid UserId, Guid MessageId, Guid OfferId, Guid? TailoredCvId, string Channel, string Tone, string IdempotencyKey)
    : ICommand<RequestWrittenMessageResponse>;