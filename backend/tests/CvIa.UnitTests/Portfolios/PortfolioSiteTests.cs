using CvIa.Domain.Portfolios;
using CvIa.Domain.Portfolios.Errors;

namespace CvIa.UnitTests.Portfolios;

/// <summary>UC-110 R4, R5, R7 : mettre son site en ligne et le retirer.</summary>
public sealed class PortfolioSiteTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 26, 9, 0, 0, TimeSpan.Zero);
    private static readonly SitePublication Publication = new("awa-ngono", ShowsPhone: false, IsListed: false);

    private readonly Portfolio _portfolio = Portfolio.Create(Guid.CreateVersion7(), Now);
    private readonly PortfolioSite _site = PortfolioSite.Create(Guid.CreateVersion7());

    [Fact]
    public void UC110_R4_a_site_needs_a_project_and_a_global_cv()
    {
        Assert.Throws<PortfolioNotReady>(() => _site.Publish(Publication, null, hasGlobalCv: true, Now));
        Assert.Throws<PortfolioNotReady>(() => _site.Publish(Publication, _portfolio, hasGlobalCv: true, Now));
        AddProject();
        Assert.Throws<PortfolioNotReady>(() => _site.Publish(Publication, _portfolio, hasGlobalCv: false, Now));
        Assert.False(_site.IsOnline);
    }

    [Fact]
    public void UC110_R4_a_withdrawn_site_keeps_its_address()
    {
        Publish();
        Assert.True(_site.IsOnline);

        _site.Unpublish();

        Assert.Equal((false, "awa-ngono"), (_site.IsOnline, _site.Address));
    }

    [Fact]
    public void UC110_R4_a_site_closes_with_its_last_project()
    {
        var project = Publish();
        Assert.False(_site.CloseIfNothingToShow(_portfolio));

        _portfolio.RemoveProject(project, Now);

        Assert.True(_site.CloseIfNothingToShow(_portfolio));
        Assert.False(_site.IsOnline);
    }

    [Fact]
    public void UC110_R7_a_deletion_closes_only_a_site_put_online_before_it()
    {
        Publish();

        Assert.False(_site.CloseIfPublishedBy(Now.AddMinutes(-1)));
        Assert.True(_site.CloseIfPublishedBy(Now));
        Assert.False(_site.IsOnline);
    }

    private Guid Publish()
    {
        var project = AddProject();
        _site.Publish(Publication, _portfolio, hasGlobalCv: true, Now);
        return project;
    }

    private Guid AddProject()
    {
        var project = PortfolioProject.Of(Guid.CreateVersion7(), "Site", "", "", []);
        _portfolio.SaveProject(project, Now);
        return project.Id;
    }
}