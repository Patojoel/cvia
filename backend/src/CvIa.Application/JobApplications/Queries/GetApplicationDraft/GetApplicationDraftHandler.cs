using CvIa.Application.Cv.Queries.GetMyCoverLetter;
using CvIa.Application.Shared;
using CvIa.Domain.Cv.Errors;
using CvIa.Domain.JobApplications;
using CvIa.Domain.JobOffers;

namespace CvIa.Application.JobApplications.Queries.GetApplicationDraft;

public sealed class GetApplicationDraftHandler(IQueryDispatcher queries) : IQueryHandler<GetApplicationDraftQuery, ApplicationDraftReadModel>
{
    public async Task<ApplicationDraftReadModel> Handle(GetApplicationDraftQuery query, CancellationToken cancellationToken)
    {
        var source = await ApplicationSource.Load(queries, query.UserId, query.OfferId, query.TailoredCvId, cancellationToken);
        var contact = source.Sheet.Contact ?? JobOfferContact.None;
        var channel = contact is { Email.Length: 0, Phone.Length: > 0 } ? ApplicationChannel.WhatsApp : ApplicationChannel.Email;
        return new ApplicationDraftReadModel(
            ApplicationChannels.ToText(channel),
            contact.Email,
            contact.Phone,
            contact.Url,
            ApplicationMessages.Subject(source.Facts),
            ApplicationMessages.Email(source.Facts),
            ApplicationMessages.WhatsApp(source.Facts),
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