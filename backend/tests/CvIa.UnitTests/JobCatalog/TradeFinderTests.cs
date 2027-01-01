using CvIa.Domain.JobCatalog;

namespace CvIa.UnitTests.JobCatalog;

/// <summary>UC-121 R2 : le métier se lit dans le titre, jamais ailleurs.</summary>
public sealed class TradeFinderTests
{
    private static readonly IReadOnlyDictionary<string, KnownTradeName> Names = TradeNames.Of(
    [
        new("2411", "Comptables", "Accountants", ["comptable", "accountant"]),
        new("3313", "Aides-comptables", "Accounting associates", ["comptable", "accountant", "aide-comptable"]),
        new("8322", "Chauffeurs", "Drivers", ["chauffeur", "driver", "chauffeur-livreur"]),
        new("5230", "Caissiers", "Cashiers", ["caissier", "caissière", "cashier"]),
        new("3434", "Chefs", "Chefs", ["chef", "chef de partie"]),
        new("cvia-social-media", "Réseaux sociaux", "Social media", ["community manager"]),
        new("2514", "Développeurs", "Developers", ["développeur c++", "développeur c#"]),
        new("5321", "Aides-soignants", "Care assistants", ["aide-soignant d'urgence", "œnologue"]),
    ]).GroupBy(name => name.Key).ToDictionary(group => group.Key, group => new KnownTradeName([.. group.Select(n => n.TradeCode)]));

    [Theory]
    [InlineData("Comptable")]
    [InlineData("Accountant")]
    [InlineData("COMPTABLES")]
    [InlineData("Comptable senior bilingue (H/F)")]
    [InlineData("Urgent - Comptable junior")]
    [InlineData("Comptable(e) – Douala")]
    [InlineData("Accountant for a transport company")]
    public void UC121_R2_accountant_and_comptable_are_the_same_trade(string title)
    {
        Assert.Equal(["2411", "3313"], Find(title));
    }

    [Theory]
    [InlineData("Caissière", "5230")]
    [InlineData("Caissiers", "5230")]
    [InlineData("Caissier/Caissière H/F", "5230")]
    [InlineData("Vendeur, caissier", null)]
    [InlineData("Community Manager", "cvia-social-media")]
    [InlineData("Chauffeur-livreur avec permis C", "8322")]
    [InlineData("Développeur C++ senior", "2514")]
    [InlineData("Développeur C# (F/H)", "2514")]
    [InlineData("Développeur", null)]
    [InlineData("Aide soignant d’urgence", "5321")]
    [InlineData("Oenologue", "5321")]
    [InlineData("Compta\u200Bble", "2411")]
    [InlineData("Chef de partie", "3434")]
    [InlineData("Chef de zone", null)]
    public void UC121_R2_a_common_name_in_either_language_gives_its_trade(string title, string? code)
    {
        Assert.Equal(code, Find(title) is [var first, ..] ? first : null);
    }

    [Theory]
    [InlineData("Directeur, voiture avec chauffeur")]
    [InlineData("Directeur avec chauffeur")]
    [InlineData("Agent")]
    [InlineData("Responsable pour les comptables")]
    [InlineData("Recherche un comptable")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData(" \u200B\u202E ")]
    public void UC121_R2_a_word_lost_after_the_head_of_the_title_is_not_a_trade(string? title)
    {
        Assert.Empty(Find(title));
    }

    [Theory]
    [InlineData("Recrutement d'un comptable")]
    [InlineData("Recrutement de 02 comptables à Douala")]
    [InlineData("Nous recrutons un(e) comptable")]
    [InlineData("On recherche des comptables")]
    [InlineData("Avis de recrutement d'un comptable")]
    [InlineData("Offre d'emploi : Recrutement d'un comptable")]
    [InlineData("Offre d’emploi - Comptable")]
    [InlineData("Poste de comptable")]
    [InlineData("Urgent : recrutement pour un comptable")]
    public void UC121_R2_a_french_lead_in_is_taken_off_before_the_trade_is_read(string title) =>
        Assert.Equal(["2411", "3313"], Find(title));

    [Theory]
    [InlineData("We are hiring an accountant")]
    [InlineData("We're hiring: accountant")]
    [InlineData("Hiring 2 accountants")]
    [InlineData("Wanted: an accountant")]
    [InlineData("Job vacancy - Accountant")]
    [InlineData("Vacancy for an accountant")]
    [InlineData("Recruitment of an accountant")]
    public void UC121_R2_an_english_lead_in_is_taken_off_before_the_trade_is_read(string title) =>
        Assert.Equal(["2411", "3313"], Find(title));

    [Theory]
    [InlineData("Nous recrutons")]
    [InlineData("Avis de recrutement")]
    [InlineData("We are hiring!")]
    public void UC121_R2_a_lead_in_alone_gives_no_trade(string title) => Assert.Empty(Find(title));

    [Fact]
    public void UC121_R2_a_very_long_title_asks_for_a_bounded_number_of_names()
    {
        var title = "comptable " + string.Join(' ', Enumerable.Repeat("mot", 100_000));

        Assert.InRange(TradeFinder.Keys(title).Count, 1, 12);
        Assert.Equal(["2411", "3313"], Find(title));
    }

    [Fact]
    public void UC121_R2_the_longest_known_name_comes_first()
    {
        Assert.Equal(["chauffeur livreur permi", "chauffeur livreur", "chauffeur"], TradeFinder.Keys("Chauffeur livreur permis"));
    }

    [Fact]
    public void UC121_R2_a_name_learnt_from_the_ai_is_worth_for_the_whole_title_only()
    {
        var names = new Dictionary<string, KnownTradeName>
        {
            ["directeur"] = new(["5223"], IsLearnt: true),
            ["directeur financier"] = new(["1211"], IsLearnt: true),
        };

        Assert.Equal(["5223"], TradeFinder.Find("Directeur, Douala", names));
        Assert.Equal(["1211"], TradeFinder.Find("Directeur financier (H/F)", names));
        Assert.Empty(TradeFinder.Find("Directeur commercial", names));
    }

    [Fact]
    public void UC121_R2_a_name_carries_three_trades_at_most_and_each_once()
    {
        var names = TradeNames.Of(
        [
            new("4", "d", "d", ["vendeur"]),
            new("2", "b", "b", ["vendeurs", "vendeur"]),
            new("1", "a", "a", ["Vendeur", " "]),
            new("3", "c", "c", ["vendeur"]),
        ]);

        Assert.Equal([new TradeName("vendeur", "1"), new TradeName("vendeur", "2"), new TradeName("vendeur", "3")], names);
    }

    private static IReadOnlyList<string> Find(string? title) => TradeFinder.Find(title, Names);
}