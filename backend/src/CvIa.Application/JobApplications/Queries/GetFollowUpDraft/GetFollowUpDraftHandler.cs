using CvIa.Application.JobApplications.Queries.GetMyApplication;
using CvIa.Application.Shared;
using CvIa.Domain.JobApplications;
using CvIa.Domain.JobOffers;

namespace CvIa.Application.JobApplications.Queries.GetFollowUpDraft;

public sealed class GetFollowUpDraftHandler(IQueryDispatcher queries) : IQueryHandler<GetFollowUpDraftQuery, ApplicationDraftReadModel>
{
    public async Task<ApplicationDraftReadModel> Handle(GetFollowUpDraftQuery query, CancellationToken cancellationToken)
    {
        var application = await queries.Send(new GetMyApplicationQuery(query.UserId, query.ApplicationId), cancellationToken);
        var source = await ApplicationSource.Load(queries, query.UserId, application.OfferId, application.TailoredCvId, cancellationToken);
        var contact = source.Sheet.Contact ?? JobOfferContact.None;
        var last = application.Sends[^1];
        var body = ApplicationMessages.FollowUp(source.Facts, application.Sends[0].SentAt);
        return new ApplicationDraftReadModel(
            last.Channel == ApplicationChannels.ToText(ApplicationChannel.WhatsApp) ? last.Channel : ApplicationChannels.ToText(ApplicationChannel.Email),
            LastRecipient(application, ApplicationChannel.Email) ?? contact.Email,
            LastRecipient(application, ApplicationChannel.WhatsApp) ?? contact.Phone,
            contact.Url,
            ApplicationMessages.FollowUpSubject(source.Facts),
            body,
            body,
            source.CvLanguage,
            HasLetter: false);
    }

    private static string? LastRecipient(ApplicationReadModel application, ApplicationChannel channel) =>
        application.Sends.LastOrDefault(send => send.Channel == ApplicationChannels.ToText(channel) && send.Recipient.Length > 0)?.Recipient;
}