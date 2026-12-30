using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Portfolios;
using CvIa.Domain.Portfolios.Errors;

namespace CvIa.UnitTests.Portfolios;

/// <summary>UC-101, UC-102 : le portfolio et ses projets. Données fictives.</summary>
public sealed class PortfolioTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 25, 9, 0, 0, TimeSpan.Zero);

    private static readonly PortfolioPicture Picture = new([1], 400, 300);

    private const string Notes = """
        Site de réservation pour un salon de coiffure à Douala. J'ai dessiné les écrans sur Figma et écrit le site en React.
        Les clients réservent sans téléphoner : 40 réservations le premier mois.
        """;

    [Fact]
    public void UC101_UC118_R1_a_portfolio_starts_with_the_template_for_every_job_and_takes_up_to_12_projects()
    {
        var portfolio = Portfolio.Create(Guid.CreateVersion7(), Now);
        Assert.Equal(PortfolioTemplates.Mosaique, portfolio.Template);
        Assert.Null(portfolio.Style);
        for (var i = 0; i < PortfolioRules.MaxProjects; i++)
        {
            portfolio.SaveProject(Project($"Projet {i}"), Now);
        }

        Assert.Throws<PortfolioProjectLimit>(() => portfolio.SaveProject(Project("Un de trop"), Now));
        // Modifier un projet existant reste possible quand le portfolio est plein.
        portfolio.SaveProject(portfolio.Projects[3] with { Title = "Nouveau titre" }, Now);
        Assert.Equal("Nouveau titre", portfolio.Projects[3].Title);
        Assert.Equal(PortfolioRules.MaxProjects, portfolio.Projects.Count);
    }

    [Fact]
    public void UC101_a_changed_project_keeps_its_place_and_its_images()
    {
        var portfolio = Portfolio.Create(Guid.CreateVersion7(), Now);
        var (first, second, image) = (Project("Premier"), Project("Second"), Guid.CreateVersion7());
        portfolio.SaveProject(first, Now);
        portfolio.SaveProject(second, Now);
        portfolio.AddImage(first.Id, image, Picture, Now);
        portfolio.AddImage(first.Id, image, Picture, Now);

        portfolio.SaveProject(PortfolioProject.Of(first.Id, "Premier, refait", "", "", []), Now);

        Assert.Equal(["Premier, refait", "Second"], portfolio.Projects.Select(p => p.Title));
        Assert.Equal(image, Assert.Single(portfolio.Projects[0].Images).Id);
        portfolio.RemoveImage(first.Id, image, Now);
        Assert.Empty(portfolio.Projects[0].Images);
        Assert.Throws<PortfolioImageNotFound>(() => portfolio.RemoveImage(first.Id, image, Now));
    }

    [Fact]
    public void UC101_a_project_has_5_images_at_most_and_must_exist()
    {
        var portfolio = Portfolio.Create(Guid.CreateVersion7(), Now);
        var project = Project("Site");
        portfolio.SaveProject(project, Now);
        for (var i = 0; i < PortfolioRules.MaxImages; i++)
        {
            portfolio.AddImage(project.Id, Guid.CreateVersion7(), Picture, Now);
        }

        Assert.Throws<PortfolioImageLimit>(() => portfolio.AddImage(project.Id, Guid.CreateVersion7(), Picture, Now));
        Assert.Throws<PortfolioProjectNotFound>(() => portfolio.AddImage(Guid.CreateVersion7(), Guid.CreateVersion7(), Picture, Now));
        Assert.Throws<PortfolioProjectNotFound>(() => portfolio.RemoveProject(Guid.CreateVersion7(), Now));
    }

    [Fact]
    public void UC101_an_unknown_template_or_a_text_too_long_is_refused()
    {
        var portfolio = Portfolio.Create(Guid.CreateVersion7(), Now);

        Assert.Throws<PortfolioTemplateUnknown>(() => portfolio.Present(new PortfolioAppearance("fancy", "soleil", [], "", ""), Now));
        Assert.Throws<PortfolioProjectInvalid>(() => portfolio.Present(new PortfolioAppearance("studio", "soleil", [], "", new string('a', PortfolioRules.MaxIntro + 1)), Now));
        Assert.Throws<PortfolioProjectInvalid>(() => Project("   "));
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("http://exemple.test/projet")]
    [InlineData("https://localhost/projet")]
    [InlineData("https://192.168.1.10/projet")]
    [InlineData("https://awa:secret@exemple.test")]
    [InlineData("exemple.test")]
    [InlineData("")]
    public void UC101_R4_a_link_leads_to_a_real_https_site(string link) => Assert.Throws<PortfolioLinkInvalid>(() => PortfolioRules.Link(link));

    [Fact]
    public void UC101_R4_a_good_link_is_kept_once() =>
        Assert.Equal(
            "https://github.com/exemple/projet",
            Assert.Single(PortfolioProject.Of(Guid.CreateVersion7(), "Site", "", "", [" https://github.com/exemple/projet", "https://github.com/exemple/projet"]).Links));

    [Fact]
    public void UC102_R2_a_description_made_of_the_candidate_s_words_is_accepted() =>
        Assert.StartsWith("Un salon de coiffure", PortfolioRules.CheckDescription(
            Notes, "Un salon de coiffure de Douala voulait des réservations sans appels. J'ai dessiné les écrans sur Figma puis écrit le site en React : 40 réservations le premier mois."), StringComparison.Ordinal);

    [Fact]
    public void UC102_R2_a_number_can_be_written_in_letters_when_the_candidate_gave_it() =>
        Assert.Contains("quarante", PortfolioRules.CheckDescription(
            Notes, "J'ai dessiné les écrans sur Figma et écrit le site en React : quarante réservations le premier mois pour ce salon."), StringComparison.Ordinal);

    [Theory]
    [InlineData("J'ai écrit ce site de réservation en React et Angular pour un salon de coiffure de Douala, avec des écrans dessinés sur Figma.")]
    [InlineData("J'ai écrit ce site de réservation en React pour un salon de coiffure de Douala, qui a reçu 400 réservations le premier mois.")]
    [InlineData("J'ai écrit ce site de réservation en React pour un salon de coiffure de Douala, à voir sur https://exemple.test maintenant.")]
    [InlineData("Un site en React.")]
    [InlineData("J'ai écrit ce site de réservation en React pour un salon de coiffure de Douala : trois cents clients réservent chaque semaine.")]
    [InlineData("J'ai écrit ce site de réservation en React pour un salon de coiffure de Douala, avec une base de données SQL et des écrans Figma.")]
    public void UC102_R2_an_invented_tool_or_result_is_refused(string written) =>
        Assert.Throws<AiOutputRejected>(() => PortfolioRules.CheckDescription(Notes, written));

    private static PortfolioProject Project(string title) => PortfolioProject.Of(Guid.CreateVersion7(), title, "", "", []);
}