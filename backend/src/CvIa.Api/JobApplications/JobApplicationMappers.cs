using CvIa.Application.JobApplications;
using CvIa.Application.JobApplications.Commands.RecordApplicationStep;
using CvIa.Application.JobApplications.Commands.RequestWrittenMessage;
using CvIa.Application.JobApplications.Commands.SendApplication;
using CvIa.Application.JobApplications.Commands.SendFollowUp;
using CvIa.Application.JobApplications.Commands.WriteApplicationNote;
using CvIa.Application.Shared;

namespace CvIa.Api.JobApplications;

/// <summary>Requête HTTP et compte du jeton vers commande : renomme et assemble, sans règle.</summary>
internal static class JobApplicationMappers
{
    public static SendApplicationCommand ToCommand(SendApplicationRequest body, ICurrentUser user) =>
        new(user.UserId, body.Id, body.SendId, body.OfferId, body.TailoredCvId,
            new ApplicationContent(ApplicationChannels.Parse(body.Channel), body.Recipient, body.Subject, body.Body));

    public static RequestWrittenMessageCommand ToCommand(Guid offerId, RequestWrittenMessageRequest body, string idempotencyKey, ICurrentUser user) =>
        new(user.UserId, body.Id, offerId, body.TailoredCvId, body.Channel, body.Tone, idempotencyKey);

    public static SendFollowUpCommand ToCommand(Guid applicationId, SendFollowUpRequest body, ICurrentUser user) =>
        new(user.UserId, applicationId, body.SendId,
            new ApplicationContent(ApplicationChannels.Parse(body.Channel), body.Recipient, body.Subject, body.Body));

    public static RecordApplicationStepCommand ToCommand(Guid applicationId, RecordApplicationStepRequest body, ICurrentUser user) =>
        new(user.UserId, applicationId, body.Id, body.Step, body.OccursAt);

    public static WriteApplicationNoteCommand ToCommand(Guid applicationId, WriteApplicationNoteRequest body, ICurrentUser user) =>
        new(user.UserId, applicationId, body.Version, body.Note);
}