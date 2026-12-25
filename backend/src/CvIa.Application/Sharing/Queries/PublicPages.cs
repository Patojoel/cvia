using CvIa.Application.Identity.Queries.GetAccountAccess;
using CvIa.Application.Shared;
using CvIa.Domain.Sharing.Errors;

namespace CvIa.Application.Sharing.Queries;

/// <summary>Le lien du jeton. <see cref="UserId"/> : le candidat, pour lire ses données par les queries de son module ; il ne sort jamais.</summary>
public sealed record PublicPageRow(Guid UserId, string Kind, Guid? TailoredCvId, bool ShowsPhone);

public interface IPublicPageReader
{
    Task<PublicPageRow?> Find(string token, CancellationToken cancellationToken);
}

/// <summary>UC-100 R4 : un lien fermé, un jeton inconnu ou un compte fermé ou en cours de suppression répondent pareil.</summary>
internal static class PublicPages
{
    public static async Task<PublicPageRow> Open(
        this IPublicPageReader reader, string token, IQueryDispatcher queries, CancellationToken cancellationToken)
    {
        var page = await reader.Find(token, cancellationToken) ?? throw new PublicLinkNotFound();
        var account = await queries.Send(new GetAccountAccessQuery(page.UserId), cancellationToken);
        return account.IsOpen ? page : throw new PublicLinkNotFound();
    }
}