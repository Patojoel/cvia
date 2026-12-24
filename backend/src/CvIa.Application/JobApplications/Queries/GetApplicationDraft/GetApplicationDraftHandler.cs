using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Application.Shared;
using CvIa.Domain.JobApplications;
using CvIa.Domain.JobOffers;

namespace CvIa.Application.JobApplications.Queries.GetApplicationDraft;

public sealed class GetApplicationDraftHandler(IQueryDispatcher queries) : IQueryHandler<GetApplicationDraftQuery, ApplicationDraftReadModel>
{
    public async Task<ApplicationDraftReadModel> Handle(GetApplicationDraftQuery query, CancellationToken cancellationToken)
    {
        var source = await ApplicationSource.Load(queries, query.UserId, query.OfferId, query.TailoredCvId, cancellationToken);
        var me = await queries.Send(new GetMeQuery(query.UserId), cancellationToken);
        var contact = source.Sheet.Contact ?? JobOfferContact.None;
        var channel = contact switch
        {
            { Email.Length: > 0 } => ApplicationChannel.Email,
            { Phone.Length: > 0 } => ApplicationChannel.WhatsApp,
            { Url.Length: > 0 } => ApplicationChannel.Site,
            _ => ApplicationChannel.Email,
        };
        return new ApplicationDraftReadModel(
            ApplicationChannels.ToText(channel),
            contact.Email,
            contact.Phone,
            contact.Url,
            ApplicationMessages.Subject(source.Facts),
            ApplicationMessages.Email(source.Facts),
            ApplicationMessages.WhatsApp(source.Facts),
            source.CvLanguage,
            await ApplicationMailComposer.HasLetter(queries, query.UserId, query.TailoredCvId, cancellationToken),
            me.EmailVerified ? me.Email : null);
    }
}