using CvIa.Application.Documents.Queries.GetMyCvLayout;
using CvIa.Application.Identity.Queries.GetAccountAccess;
using CvIa.Application.Shared;
using CvIa.Domain.Documents;
using CvIa.Domain.Portfolios;
using CvIa.Domain.Portfolios.Errors;

namespace CvIa.Application.Portfolios.Queries.GetPublicPortfolio;

/// <summary>Un site qu'on peut montrer. <see cref="UserId"/> : le candidat, pour lire ses données ; il ne sort jamais.</summary>
public sealed record PublicSiteRow(Guid UserId, bool ShowsPhone, bool IsListed);

public interface IPublicSiteReader
{
    /// <summary><c>null</c> sauf si le site est en ligne, avec au moins un projet et un CV global.</summary>
    Task<PublicSiteRow?> Find(string address, CancellationToken cancellationToken);
}

/// <summary>UC-110 R8 : adresse inconnue, site retiré et compte en cours de suppression répondent pareil.</summary>
internal static class PublicSites
{
    public static async Task<PublicSiteRow> Open(
        this IPublicSiteReader reader, string address, IQueryDispatcher queries, CancellationToken cancellationToken)
    {
        // Une adresse mal écrite n'existe pas : elle n'arrive pas jusqu'à la base.
        var site = SiteAddress.IsWellFormed(address) ? await reader.Find(address, cancellationToken) : null;
        if (site is null || !(await queries.Send(new GetAccountAccessQuery(site.UserId), cancellationToken)).IsOpen)
        {
            throw new PortfolioSiteNotFound();
        }

        return site;
    }

    /// <summary>La photo suit le choix de la mise en page du CV, comme sa page publique (UC-100). Reste à savoir s'il y en a une.</summary>
    public static async Task<bool> ShowsPhoto(IQueryDispatcher queries, Guid userId, CancellationToken cancellationToken)
    {
        var layout = await queries.Send(new GetMyCvLayoutQuery(userId), cancellationToken);
        return CvFormats.ShowsPhoto(layout.Format, layout.ShowPhoto);
    }
}