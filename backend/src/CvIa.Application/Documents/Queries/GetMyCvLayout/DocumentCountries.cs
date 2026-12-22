using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Application.Shared;
using CvIa.Domain.Documents.Errors;

namespace CvIa.Application.Documents.Queries.GetMyCvLayout;

/// <summary>Les réglages du pays du compte ; le pays se lit par la query d'<c>Identity</c>.</summary>
public static class DocumentCountries
{
    public static async Task<DocumentCountrySettings> OfUser(
        Guid userId, IQueryDispatcher queries, IDocumentCountryReader countries, CancellationToken cancellationToken)
    {
        var me = await queries.Send(new GetMeQuery(userId), cancellationToken);
        return await countries.Find(me.CountryCode, cancellationToken) ?? throw new DocumentCountryNotConfigured();
    }
}