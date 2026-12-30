using CvIa.Application.Cv;
using CvIa.Domain.Cv;

namespace CvIa.UnitTests.Cv;

/// <summary>UC-108 : un lien ne se perd nulle part.</summary>
public sealed class CvLinkKeepingTests
{
    private static readonly CvLink Linked = new("https://linkedin.com/in/awa", OnCv: true);
    private static readonly CvLink Hub = new("https://github.com/awa", OnCv: false);

    private static readonly CvDocument Cv = CvDocument.Empty with
    {
        Identity = new CvIdentity("Awa Ngono", "Développeuse", "Douala", "", ""),
        Links = [Linked, Hub],
    };

    /// <summary>Un document tel qu'un écran d'avant UC-108 l'envoie : sans la rubrique.</summary>
    private static readonly CvDocument Unaware = CvDocumentJson.Deserialize(
        """{"identity":{"fullName":"Awa","headline":"","city":"","phone":"","email":""},"summary":"","experiences":[],"educations":[],"skills":[],"languages":[],"projects":[],"volunteering":[],"interests":[]}""");

    private static readonly DateTimeOffset Now = new(2026, 12, 26, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void UC108_S5_a_cv_saved_before_links_reads_without_any() => Assert.Empty(Unaware.Links);

    [Fact]
    public void UC108_a_document_is_stored_and_read_with_its_links() =>
        Assert.Equal([Linked, Hub], CvDocumentJson.Deserialize(CvDocumentJson.Serialize(Cv)).Links);

    [Fact]
    public void UC108_a_document_without_links_is_stored_as_before_so_its_score_stays_valid()
    {
        Assert.DoesNotContain("links", CvDocumentJson.Serialize(Unaware), StringComparison.Ordinal);
        Assert.Equal(CvSourceHash.OfGlobalCv(Cv with { Links = [] }), CvSourceHash.OfGlobalCv(Cv));
    }

    [Fact]
    public void UC108_R3_a_link_is_shown_on_the_cv_by_default() =>
        Assert.True(CvDocumentJson.Deserialize(
            CvDocumentJson.Serialize(Cv).Replace(",\"onCv\":true", "", StringComparison.Ordinal)).Links[0].OnCv);

    [Fact]
    public void UC108_editing_without_the_links_keeps_them_and_an_empty_list_removes_them()
    {
        var cv = GlobalCv.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), Cv, Now);

        cv.Edit(Unaware, Now);
        Assert.Equal([Linked, Hub], cv.Document.Links);

        cv.Edit(Unaware with { Links = [] }, Now);
        Assert.Empty(cv.Document.Links);
    }

    [Fact]
    public void UC108_editing_an_adapted_cv_without_the_links_keeps_them()
    {
        var cv = TailoredCv.Request(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), "Poste", Now);
        cv.Fill(new TailoredCvContent(Cv, "fr", null, null));

        cv.Edit(Unaware);

        Assert.Equal([Linked, Hub], cv.Content!.Document.Links);
    }

    [Fact]
    public void UC108_the_guided_draft_keeps_the_links_and_forgets_them_with_the_deleted_cv()
    {
        var draft = CvDraft.Start(Guid.CreateVersion7(), Cv, "identity", Now);

        draft.Save(Unaware, "finish", Now);
        Assert.Equal([Linked, Hub], draft.Document.Links);

        draft.KeepOnly(Cv.Identity, Now);
        Assert.Empty(draft.Document.Links);
    }

    [Fact]
    public void UC108_R4_a_public_page_never_shows_a_link_switched_off() =>
        Assert.Equal([Linked], CvPrivacy.ForPublic(Cv, showsPhone: true).Links);

    [Fact]
    public void UC108_updating_an_adapted_cv_adds_the_new_links()
    {
        var tailored = Cv with { Links = [Linked] };

        Assert.True(TailoredCvRules.NeedsRefresh(Cv, tailored));
        Assert.Equal([Linked, Hub], TailoredCvRules.Refresh(Cv, tailored).Links);
        Assert.False(TailoredCvRules.NeedsRefresh(Cv, Cv));
        // Retiré du CV adapté depuis l'adaptation : il ne revient pas.
        Assert.Equal([Linked], TailoredCvRules.Refresh(Cv, tailored, original: Cv).Links);
    }

    [Fact]
    public void UC108_translating_and_improving_keep_the_links()
    {
        var cv = Cv with { Summary = "Développeuse à Douala." };

        var same = CvTranslationRules.TextsOf(cv).Select(text => new TranslatedText(text.Index, text.Text)).ToList();
        Assert.Equal([Linked, Hub], CvTranslationRules.Apply(cv, same, "en").Links);
        Assert.Equal(
            [Linked, Hub],
            CvImprovementRules.Keep(cv, cv with { Summary = "Développeuse.", Links = [new CvLink("https://invente.exemple.cm")] }, [CvSection.Summary]).Links);
    }

    [Fact]
    public void UC108_R5_the_adapted_cv_shows_the_links_the_offer_asks_for_and_no_other()
    {
        var instagram = new CvLink("https://instagram.com/awa", OnCv: false);
        var global = Cv with { Links = [Linked, Hub, instagram] };
        var written = new WrittenCv(null, [new WrittenLine(CvLineKinds.Skill, "https://pirate.exemple.cm", ["S0"], null)]);

        var result = TailoringRules.Assemble(global, written, new TailoringContext("Développeuse", [], [], []) { AskedLinks = ["github"] });

        Assert.Equal([Linked, Hub with { OnCv = true }, instagram], result.Document.Links);
    }

    [Theory]
    [InlineData("Awa Ngono\nlinkedin.com/in/awa-sall", "https://linkedin.com/in/awa-sall")]
    [InlineData("GitHub : https://github.com/awa.", "https://github.com/awa")]
    [InlineData("Mon site (www.awa.exemple.cm), à voir", "https://www.awa.exemple.cm/")]
    [InlineData("Portfolio : awa.exemple.cm", "https://awa.exemple.cm/")]
    [InlineData("awa.github.io/projets", "https://awa.github.io/projets")]
    [InlineData("youtube.com/@awa", "https://youtube.com/@awa")]
    public void UC108_R8_an_address_written_in_the_file_becomes_a_link(string text, string url) =>
        Assert.Equal([new CvLink(url)], CvLinks.FoundIn(text));

    [Theory]
    [InlineData("awa.ngono@github.com")]
    [InlineData("awa.github.io@exemple.cm")]
    [InlineData("Node.js, ASP.NET, Vue.js/Nuxt.js, Socket.IO")]
    [InlineData("http://github.com/awa")]
    [InlineData("https://192.168.1.1/admin")]
    [InlineData("javascript:alert(1)")]
    [InlineData("github.com")]
    [InlineData(null)]
    public void UC108_R8_emails_tools_and_unsafe_addresses_are_ignored(string? text) => Assert.Empty(CvLinks.FoundIn(text));

    [Fact]
    public void UC108_R8_each_address_once_and_8_at_most()
    {
        var text = "github.com/awa https://www.github.com/awa/ " + string.Join(' ', Enumerable.Range(0, 12).Select(i => $"https://exemple.cm/{i}"));

        Assert.Equal(CvLinks.Max, CvLinks.FoundIn(text).Count);
        Assert.Equal("https://github.com/awa", CvLinks.FoundIn(text)[0].Url);
    }

    [Fact]
    public void UC108_R8_the_links_of_an_import_come_from_the_file_never_from_the_assistant()
    {
        var read = Cv with { Links = [new CvLink("https://invente.exemple.cm")] };

        Assert.Equal([new CvLink("https://github.com/awa")], CvLinks.OfImport(read, "Awa Ngono\ngithub.com/awa").Links);
        // Une image : pas de texte à lire, donc aucun lien.
        Assert.Empty(CvLinks.OfImport(read, fileText: null).Links);
    }

    [Fact]
    public void UC108_R5_an_update_switches_on_the_asked_links_it_adds_and_respects_those_switched_off_by_hand()
    {
        var cv = TailoredCv.Request(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), "Poste", Now);
        cv.Fill(new TailoredCvContent(Cv with { Links = [] }, "fr", null, null));

        cv.Refresh(Cv with { Links = [Linked with { OnCv = false }, Hub] }, ["github"]);
        Assert.Equal([Linked with { OnCv = false }, Hub with { OnCv = true }], cv.Content!.Document.Links);

        cv.Edit(cv.Content.Document with { Links = [Linked, Hub] });
        cv.Refresh(Cv, ["github"]);
        Assert.Equal([Linked, Hub], cv.Content.Document.Links);
    }
}