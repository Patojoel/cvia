using CvIa.Domain.JobCatalog;

namespace CvIa.UnitTests.JobCatalog;

/// <summary>UC-120 R5 à R8 : rien d'inventé dans ce qui est gardé d'une annonce.</summary>
public sealed class PostingGuardTests
{
    private const string Url = "https://a.exemple.test/annonces/1";
    private static readonly DateOnly Today = new(2026, 12, 31);

    private const string Page = """
        Comptable général
        Entreprise : Sawa SARL
        Lieu : Douala
        Contrat à durée indéterminée. Salaire : 250 000 FCFA
        Publié il y a 3 jours. Date limite : 15 janvier 2027
        Tenir la caisse
        Écrivez à rh@sawa.cm ou au +237 699 00 11 22, voir https://sawa.cm/offres
        """;

    private static CatalogReading Check(PostingDraft draft, string page = Page) => PostingGuard.Check(Url, draft, page, Today);

    [Fact]
    public void UC120_R7_a_field_found_in_the_page_is_kept_and_any_other_is_emptied()
    {
        var read = Check(new PostingDraft(
            "Comptable général", "Sawa SARL", "Yaoundé", "cdi", "900 000 FCFA", Missions: ["Tenir la caisse", "Diriger l'usine"],
            Skills: ["Sage"]));

        Assert.Equal(("Comptable général", "Sawa SARL", "", "cdi", ""), (read.Title, read.Company, read.Location, read.ContractType, read.Salary));
        Assert.Equal(["Tenir la caisse"], read.Missions);
        Assert.Empty(read.Skills);
        Assert.True(read.ReadByAi);
    }

    [Fact]
    public void UC120_R7_a_structured_block_that_lies_gives_nothing_the_page_does_not_say()
    {
        var read = Check(new PostingDraft("Directeur général", "Autre SA", IsStructured: true, IsRemote: false));

        Assert.Equal(("", ""), (read.Title, read.Company));
    }

    [Fact]
    public void UC120_R7_a_contract_or_a_remote_post_the_page_does_not_say_is_not_kept()
    {
        var read = Check(new PostingDraft("Comptable général", ContractType: "freelance", IsRemote: true, IsResidentsOnly: true));

        Assert.Equal(("", false, false), (read.ContractType, read.IsRemote, read.IsResidentsOnly));
    }

    [Fact]
    public void UC120_R5_the_dates_are_computed_from_what_the_page_says()
    {
        var read = Check(new PostingDraft(PostedOn: "il y a 3 jours", Deadline: "15 janvier 2027"));

        Assert.Equal((new DateOnly(2026, 12, 28), new DateOnly(2027, 1, 15)), (read.PostedOn, read.Deadline));
    }

    [Theory]
    [InlineData("15 janvier 2027")]
    [InlineData("Date limite : 15 janvier 2027")]
    public void UC120_R5_a_deadline_is_never_a_posting_date(string extract)
    {
        Assert.Null(Check(new PostingDraft(PostedOn: extract)).PostedOn);
    }

    [Fact]
    public void UC120_R5_a_date_the_page_does_not_write_stays_empty()
    {
        Assert.Null(Check(new PostingDraft(PostedOn: "2 décembre 2026")).PostedOn);
    }

    [Fact]
    public void UC119_R10_the_contact_is_said_and_never_copied()
    {
        var read = Check(new PostingDraft(
            "Comptable général", Missions: ["Écrivez à rh@sawa.cm ou au +237 699 00 11 22, voir https://sawa.cm/offres"],
            Email: "rh@sawa.cm"));

        Assert.True(read.HasContact);
        var everything = string.Join(' ', [read.Title, .. read.Missions, .. read.Skills]);
        Assert.DoesNotContain("rh@", everything, StringComparison.Ordinal);
        Assert.DoesNotContain("699 00 11 22", everything, StringComparison.Ordinal);
        Assert.DoesNotContain("https://", everything, StringComparison.Ordinal);
    }

    [Fact]
    public void UC120_R7_invisible_characters_and_long_texts_do_not_come_out()
    {
        var read = Check(new PostingDraft("Comp\u200Btable\u202E"), "Comp\u200Btable\u202E " + new string('a', 5_000));

        Assert.DoesNotContain('\u202E', read.Title);
    }

    [Theory]
    [InlineData("699/12/34/56")]
    [InlineData("699 - 12 - 34 - 56")]
    [InlineData("699·12·34·56")]
    [InlineData("699 – 12 – 34 – 56")]
    [InlineData("699—12—34—56")]
    [InlineData("awa.ngono @ exemple . com")]
    [InlineData("awa.ngôno@exemple.com")]
    [InlineData("awa [arobase] exemple.com")]
    [InlineData("t.me/awangono")]
    [InlineData("wa.me/237699123456")]
    [InlineData("200 000 FCFA 699123456")]
    public void UC120_R15_a_contact_written_in_other_ways_is_seen_and_removed(string contact)
    {
        var page = $"Comptable\nAppelez {contact}";

        var read = Check(new PostingDraft("Comptable", Missions: [$"Appelez {contact}"]), page);

        Assert.True(read.HasContact);
        var kept = string.Join(' ', read.Missions);
        foreach (var trace in new[] { "699", "awa", "t.me", "wa.me" })
        {
            Assert.DoesNotContain(trace, kept, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("Tel699123456")]
    [InlineData("WhatsApp699123456")]
    [InlineData("699,12,34,56")]
    [InlineData("699_12_34_56")]
    [InlineData("699*12*34*56")]
    [InlineData("awa.ngono arobase exemple point com")]
    [InlineData("bit.ly/2abc")]
    [InlineData("exemple.africa/offre")]
    [InlineData("exemple.ng")]
    [InlineData("telegram.me/awangono")]
    public void UC120_R15_a_contact_stuck_to_a_title_does_not_come_out(string contact)
    {
        var read = Check(new PostingDraft($"Vendeur {contact}", IsStructured: true), $"Vendeur {contact}\nVente en boutique");

        Assert.Equal("Vendeur", read.Title);
    }

    [Theory]
    [InlineData("Développeur Node.js/React")]
    [InlineData("Développeur ASP.NET")]
    [InlineData("Développeur ASP.NET/Vue.js")]
    [InlineData("Conducteur poids lourds H/F")]
    [InlineData("Agent REF20261231")]
    public void UC120_R5_a_title_that_only_looks_like_an_address_is_kept(string title) =>
        Assert.Equal(title, Check(new PostingDraft(title, IsStructured: true), $"{title}\nDouala").Title);

    [Theory]
    [InlineData("Salaire : 250 000 - 300 000 FCFA")]
    [InlineData("Salaire : 250,000 - 300,000 FCFA")]
    [InlineData("Horaires : 08:00 - 17:00")]
    [InlineData("Salaire : 10 000 000 FCFA - 15 000 000 FCFA")]
    [InlineData("Date limite : 31/12/2026")]
    [InlineData("Campagne 2026/2027")]
    [InlineData("Budget XAF 25000000")]
    public void UC120_R15_an_amount_or_a_date_is_not_a_phone_number(string line) => Assert.False(PostingText.HasContact(line));

    [Fact]
    public void UC120_R7_a_giant_field_is_bounded_before_it_is_read()
    {
        var giant = string.Concat(Enumerable.Repeat("a.", 200_000)) + string.Concat(Enumerable.Repeat("1 ", 200_000));

        var read = Check(new PostingDraft(giant, giant, giant, "cdi", giant, giant, giant, Missions: [giant], Email: giant), "Comptable");

        Assert.Equal(("", ""), (read.Title, read.Company));
    }
}