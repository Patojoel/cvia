using CvIa.Application.Cv.Queries.GetMyCoverLetter;
using CvIa.Application.JobApplications.Queries.GetMyWrittenMessage;
using CvIa.Application.Shared;
using CvIa.Domain.Cv.Errors;
using CvIa.Domain.JobApplications;
using CvIa.Domain.JobOffers;

namespace CvIa.Application.JobApplications.Queries.GetApplicationDraft;

public sealed class GetApplicationDraftHandler(IQueryDispatcher queries, IMyWrittenMessagesReader messages) : IQueryHandler<GetApplicationDraftQuery, ApplicationDraftReadModel>
{
    public async Task<ApplicationDraftReadModel> Handle(GetApplicationDraftQuery query, CancellationToken cancellationToken)
    {
        var source = await ApplicationSource.Load(queries, query.UserId, query.OfferId, query.TailoredCvId, cancellationToken);
        var contact = source.Sheet.Contact ?? JobOfferContact.None;
        var channel = contact is { Email.Length: 0, Phone.Length: > 0 } ? ApplicationChannel.WhatsApp : ApplicationChannel.Email;
        // UC-098 : un message déjà écrit et payé se retrouve ; sinon, le message composé.
        var written = await messages.LatestReady(query.UserId, query.OfferId, cancellationToken);
        var email = written.FirstOrDefault(message => message.Channel == ApplicationChannels.ToText(ApplicationChannel.Email));
        var whatsApp = written.FirstOrDefault(message => message.Channel == ApplicationChannels.ToText(ApplicationChannel.WhatsApp));
        return new ApplicationDraftReadModel(
            ApplicationChannels.ToText(channel),
            contact.Email,
            contact.Phone,
            contact.Url,
            email?.Subject ?? ApplicationMessages.Subject(source.Facts),
            email?.Body ?? ApplicationMessages.Email(source.Facts),
            whatsApp?.Body ?? ApplicationMessages.WhatsApp(source.Facts),
            source.CvLanguage,
            await HasLetter(query.UserId, query.TailoredCvId, cancellationToken));
    }

    private async Task<bool> HasLetter(Guid userId, Guid? tailoredCvId, CancellationToken cancellationToken)
    {
        if (tailoredCvId is not { } id)
        {
            return false;
        }

        try
        {
            return (await queries.Send(new GetMyCoverLetterQuery(userId, id), cancellationToken)).Body is not null;
        }
        catch (CoverLetterNotFound)
        {
            return false;
        }
    }
}