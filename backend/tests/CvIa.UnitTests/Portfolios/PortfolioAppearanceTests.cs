using CvIa.Domain.Portfolios;
using CvIa.Domain.Portfolios.Errors;

namespace CvIa.UnitTests.Portfolios;

/// <summary>UC-109, UC-118 : l'allure du site.</summary>
public sealed class PortfolioAppearanceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 26, 9, 0, 0, TimeSpan.Zero);
    private static readonly PortfolioAppearance Chosen = new("fil", "nuit", [], "", "");

    private readonly Portfolio _portfolio = Portfolio.Create(Guid.CreateVersion7(), Now);

    [Theory]
    [InlineData("atelier", "nuit", "PORTFOLIO_TEMPLATE_UNKNOWN")]
    [InlineData("fil", "terre", "PORTFOLIO_PALETTE_UNKNOWN")]
    public void UC118_R1_R2_an_unknown_choice_is_refused(string template, string palette, string code)
    {
        var refused = Assert.ThrowsAny<Domain.Shared.Errors.BusinessRuleViolation>(
            () => _portfolio.Present(Chosen with { Template = template, Palette = palette }, Now));

        Assert.Equal(code, refused.Code);
        Assert.Null(_portfolio.Style);
    }

    [Fact]
    public void UC109_R3_only_four_sections_can_be_hidden_each_once_in_a_fixed_order()
    {
        Assert.Throws<PortfolioSectionUnknown>(() => _portfolio.Present(Chosen with { HiddenSections = ["contact"] }, Now));

        _portfolio.Present(Chosen with { HiddenSections = ["links", "about", "links"] }, Now);

        Assert.Equal(["about", "links"], _portfolio.Style!.HiddenSections);
    }

    [Fact]
    public void UC109_R5_R6_texts_have_a_bound()
    {
        Assert.Throws<PortfolioProjectInvalid>(() => _portfolio.Present(Chosen with { Headline = new string('a', 101) }, Now));
        Assert.Throws<PortfolioProjectInvalid>(() => Project().WithFacts(new string('a', 21), ""));
        Assert.Throws<PortfolioProjectInvalid>(() => Project().WithFacts("", new string('a', 81)));

        var dated = Project().WithFacts("2024 à 2026", "Salon Awa,\nDouala");

        Assert.Equal(("2024 à 2026", "Salon Awa, Douala"), (dated.Year, dated.Place));
    }

    [Theory]
    [InlineData("kiosque", "soleil")]
    [InlineData("mosaique", "lagune")]
    [InlineData("defile", "hibiscus")]
    [InlineData("sommaire", "craie")]
    [InlineData("studio", "nuit")]
    [InlineData("fil", "foret")]
    public void UC118_R2_each_template_has_its_starting_colour(string template, string palette)
    {
        var style = PortfolioStyle.StartOf(template);

        Assert.Equal(palette, style.Palette);
        Assert.Contains(template, PortfolioTemplates.All);
        Assert.Empty(style.HiddenSections);
    }

    private static PortfolioProject Project() => PortfolioProject.Of(Guid.CreateVersion7(), "Site", "", "", []);
}