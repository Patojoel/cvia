using CvIa.Domain.Portfolios.Errors;
using CvIa.Domain.Shared;

namespace CvIa.Domain.Portfolios;

/// <summary>Ce que le candidat choisit en mettant son site en ligne.</summary>
public sealed record SitePublication(string Address, bool ShowsPhone, bool IsListed);

/// <summary>
/// UC-110 : le site du compte (un seul, son id est celui du compte). Son adresse lui reste tant qu'il n'en prend pas une autre ; il est en
/// ligne quand <see cref="PublishedAt"/> a une date. Qu'une adresse serve à un seul compte est tenu par la base.
/// </summary>
public sealed class PortfolioSite : AggregateRoot
{
    private PortfolioSite(Guid userId)
        : base(userId) => Address = "";

    private PortfolioSite(Guid userId, SitePublication publication, DateTimeOffset? publishedAt, int version)
        : base(userId, version)
    {
        Address = publication.Address;
        ShowsPhone = publication.ShowsPhone;
        IsListed = publication.IsListed;
        PublishedAt = publishedAt;
    }

    public Guid UserId => Id;

    public string Address { get; private set; }

    public bool ShowsPhone { get; private set; }

    /// <summary>R5 : faux, les moteurs de recherche sont priés de ne pas le montrer.</summary>
    public bool IsListed { get; private set; }

    public DateTimeOffset? PublishedAt { get; private set; }

    public bool IsOnline => PublishedAt is not null;

    public static PortfolioSite Create(Guid userId) => new(userId);

    public static PortfolioSite Restore(Guid userId, SitePublication publication, DateTimeOffset? publishedAt, int version) =>
        new(userId, publication, publishedAt, version);

    /// <summary>R4 : un CV global et un projet. Sert aussi à changer les réglages ou l'adresse, l'ancienne étant alors libérée.</summary>
    public void Publish(SitePublication publication, Portfolio? portfolio, bool hasGlobalCv, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(publication);
        var address = SiteAddress.Read(publication.Address);
        if (!hasGlobalCv || portfolio is null || portfolio.Projects.Count == 0)
        {
            throw new PortfolioNotReady();
        }

        Address = address;
        ShowsPhone = publication.ShowsPhone;
        IsListed = publication.IsListed;
        PublishedAt = now;
    }

    public void Unpublish() => PublishedAt = null;

    /// <summary>R4 : sans plus aucun projet, le site se retire. Vrai s'il vient de l'être.</summary>
    public bool CloseIfNothingToShow(Portfolio portfolio)
    {
        ArgumentNullException.ThrowIfNull(portfolio);
        return portfolio.Projects.Count == 0 && Close();
    }

    /// <summary>R7 : retire un site mis en ligne avant ce fait ; un site remis en ligne depuis reste. Vrai s'il vient de l'être.</summary>
    public bool CloseIfPublishedBy(DateTimeOffset instant) => PublishedAt <= instant && Close();

    private bool Close()
    {
        var wasOnline = IsOnline;
        Unpublish();
        return wasOnline;
    }
}

public interface IPortfolioSiteRepository
{
    Task<PortfolioSite?> Find(Guid userId, CancellationToken cancellationToken);

    /// <summary>Une adresse tenue par un autre compte : <see cref="PortfolioAddressTaken"/> à l'écriture.</summary>
    Task Save(PortfolioSite site, CancellationToken cancellationToken);
}