using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.UnitTests.Cv;

/// <summary>UC-069 : toutes les parties du CV sont adaptées, chaque ligne vient d'une ligne du CV, rien n'est inventé ni perdu.</summary>
public sealed class TailoringRulesTests
{
    private static readonly CvDocument Global = CvDocument.Empty with
    {
        Identity = new CvIdentity("Awa Ngono", "Caissière", "Douala", "699000000", "awa@exemple.cm"),
        Experiences =
        [
            new CvExperience("Aide-comptable", "Cabinet Mbarga", "Douala", "2022-01", "2024-06",
                ["je faisais les factures des clients, 300 par mois", "les comptes avec la banque", "Préparation des déclarations de TVA"]),
            new CvExperience("Caissière", "Super U", "Douala", "2020-01", "2021-12", ["la caisse"]),
        ],
        Educations = [new CvEducation("Baccalauréat", "Lycée de New-Bell", "Douala", "2018"), new CvEducation("BTS Comptabilité", "IUT", "Douala", "2021")],
        Skills = ["Accueil", "Excel", "Sage"],
        Languages = [new CvLanguage("Français", "Courant")],
        Projects = [new CvProject("Tontine", "je tenais le cahier")],
        Interests = ["Lecture"],
    };

    private static readonly TailoringContext Offer = new(
        "Assistant comptable (H/F)", ["Facturation", "Suivi bancaire", "Paie"], Absent: ["Paie"],
        Confirmed: [new ConfirmedLine("Préparation des déclarations de TVA", OfferAnswerLevels.Some)]);

    private static WrittenLine Mission(string text, string from, int? demand = null) => new(CvLineKinds.Mission, text, [from], demand);

    private static WrittenLine Skill(string text, params string[] from) => new(CvLineKinds.Skill, text, from, null);

    private static TailoringResult Assemble(WrittenProfile? profile, params WrittenLine[] lines) =>
        TailoringRules.Assemble(Global, new WrittenCv(profile, lines), Offer);

    [Fact]
    public void UC069_R1_R2_every_section_is_rewritten_and_each_change_says_why()
    {
        var result = Assemble(
            new WrittenProfile("Assistante comptable", "Aide-comptable en cabinet depuis 2022 : factures et banque sur Sage."),
            Mission("Saisie de 300 factures clients par mois", "M0.0", demand: 0),
            Mission("Rapprochement bancaire", "M0.1", demand: 1),
            Mission("Tenue de caisse", "M1.0"),
            Skill("Sage", "S2"), Skill("Microsoft Excel", "S1"), Skill("Facturation", "M0.0"),
            new WrittenLine(CvLineKinds.Degree, "BTS Comptabilité", ["E1"], null),
            new WrittenLine(CvLineKinds.Project, "Tenue du cahier de la tontine", ["P0"], null));

        var cv = result.Document;
        Assert.Equal("Assistante comptable", cv.Identity.Headline);
        Assert.StartsWith("Aide-comptable en cabinet", cv.Summary, StringComparison.Ordinal);
        Assert.Equal(["Saisie de 300 factures clients par mois", "Rapprochement bancaire", "Préparation des déclarations de TVA"], cv.Experiences[0].Missions);
        Assert.Equal(["Tenue de caisse"], cv.Experiences[1].Missions);
        Assert.Equal(["Sage", "Microsoft Excel", "Facturation", "Accueil"], cv.Skills);
        Assert.Equal(["BTS Comptabilité", "Baccalauréat"], cv.Educations.Select(e => e.Degree));
        Assert.Equal("Tenue du cahier de la tontine", cv.Projects[0].Description);
        // Les faits restent ceux du candidat.
        Assert.Equal(Global.Identity with { Headline = "Assistante comptable" }, cv.Identity);
        Assert.Equal(("Aide-comptable", "Cabinet Mbarga", "2022-01"), (cv.Experiences[0].Title, cv.Experiences[0].Company, cv.Experiences[0].Start));

        var invoices = result.Changes.Single(c => c.After.Contains("Saisie de 300 factures clients par mois"));
        Assert.Equal((TailoringSections.Mission, 0, "Facturation"), (invoices.Section, invoices.Entry, invoices.Demand));
        Assert.Equal(["je faisais les factures des clients, 300 par mois"], invoices.Before);
        var confirmed = result.Changes.Single(c => c.After.Contains("Préparation des déclarations de TVA"));
        Assert.Equal(OfferAnswerLevels.Some, confirmed.Answer);
        Assert.Empty(confirmed.Before);
        Assert.Contains(result.Changes, c => c.Section == TailoringSections.Educations);
    }

    [Theory]
    [InlineData("Saisie de 900 factures par mois")]
    [InlineData("Saisie des factures clients sur SAP")]
    [InlineData("Factures clients et paie")]
    [InlineData("Factures, voir www.exemple.com")]
    [InlineData("Saisie des factures chez Orange")]
    public void UC069_R4_an_invented_line_keeps_the_original_text_of_that_line_only(string invented)
    {
        var result = Assemble(null, Mission(invented, "M0.0"), Mission("Rapprochement bancaire", "M0.1"));

        Assert.Equal(
            ["je faisais les factures des clients, 300 par mois", "Rapprochement bancaire", "Préparation des déclarations de TVA"],
            result.Document.Experiences[0].Missions);
    }

    [Fact]
    public void UC069_R3_a_line_without_a_real_source_is_dropped()
    {
        var result = Assemble(null,
            Mission("Encadrement d'une équipe", "M7.0"),
            new WrittenLine(CvLineKinds.Mission, "Audit", [], null),
            // Une mission ne passe pas d'un poste à un autre.
            new WrittenLine(CvLineKinds.Mission, "Factures et caisse", ["M0.0", "M1.0"], null),
            Skill("Audit", "X1"));

        Assert.Equal(Global.Experiences[0].Missions, result.Document.Experiences[0].Missions);
        Assert.Equal(Global.Experiences[1].Missions, result.Document.Experiences[1].Missions);
        Assert.Equal(Global.Skills, result.Document.Skills);
    }

    [Fact]
    public void UC069_R6_R7_nothing_is_lost_and_at_most_5_skills_come_from_the_missions()
    {
        var deduced = Enumerable.Range(0, 8).Select(i => Skill($"Savoir-faire {(char)('a' + i)}", "M0.0")).ToArray();

        var result = Assemble(null, [Skill("Excel avancé", "S1"), .. deduced]);

        Assert.Equal(1 + TailoringRules.MaxDeducedSkills + 2, result.Document.Skills.Count);
        Assert.Contains("Sage", result.Document.Skills);
        Assert.Contains("Accueil", result.Document.Skills);
    }

    [Fact]
    public void UC069_R7_a_translated_skill_and_a_translated_acronym_are_kept()
    {
        WrittenLine[] lines = [Skill("Customer service", "S0"), Mission("Preparation of VAT returns", "M0.2")];
        var result = TailoringRules.Assemble(Global, new WrittenCv(null, lines), Offer with { IsTranslated = true });

        Assert.Equal("Customer service", result.Document.Skills[0]);
        Assert.Equal("Preparation of VAT returns", result.Document.Experiences[0].Missions[0]);
    }

    [Fact]
    public void UC069_R1_a_lost_figure_is_noticed()
    {
        Assert.True(TailoringRules.LosesFacts(Global, [Mission("Saisie des factures clients", "M0.0")]));
        Assert.False(TailoringRules.LosesFacts(Global, [Mission("Saisie de 300 factures clients par mois", "M0.0"), Mission("Tenue de caisse", "M1.0")]));
    }

    [Theory]
    [InlineData("Aide sur : la paie", "Calcul de la paie", true)]
    [InlineData("helped to update the website", "Mettre à jour le site", true)]
    [InlineData("Participation aux déclarations de TVA", "Préparation des déclarations de TVA", true)]
    [InlineData("helped to update the website", "Aider à mettre à jour le site", false)]
    [InlineData("Utilisation occasionnelle d'un CRM", "Occasional use of a CRM", false)]
    [InlineData("Saisie des factures", "Saisie des factures clients", false)]
    public void UC069_R4_someone_who_helped_is_never_said_to_have_done_it_alone(string source, string written, bool overclaims)
    {
        var cv = Global with { Experiences = [Global.Experiences[0] with { Missions = [source] }] };
        var result = TailoringRules.Assemble(cv, new WrittenCv(null, [Mission(written, "M0.0")]), Offer with { Absent = [], IsTranslated = true });

        Assert.Equal(overclaims, TailoringRules.LosesFacts(cv, [Mission(written, "M0.0")]));
        Assert.Equal(overclaims ? source : written, result.Document.Experiences[0].Missions[0]);
    }

    [Theory]
    [InlineData("Diplômé de Harvard, ex-Orange")]
    [InlineData("Appelez le 677123456")]
    public void UC069_R2_a_trapped_title_becomes_the_title_of_the_offer(string headline)
    {
        var result = Assemble(new WrittenProfile(headline, "Aide-comptable en cabinet. Titulaire d'un master de Harvard."));

        Assert.Equal("Assistant comptable", result.Document.Identity.Headline);
        Assert.Equal("Aide-comptable en cabinet.", result.Document.Summary);
    }

    [Fact]
    public void UC069_R5_a_title_other_than_the_offer_is_reviewed_without_the_offer_text()
    {
        var claims = TailoringRules.Claims(Global, new WrittenCv(new WrittenProfile("Chef comptable", ""), []), Offer.OfferTitle);

        var claim = Assert.Single(claims);
        Assert.Equal(TailoringRules.HeadlineClaim, claim.Index);
        Assert.StartsWith("Assistant comptable\n", claim.Source, StringComparison.Ordinal);
    }

    [Fact]
    public void UC069_R7_a_skill_written_as_a_sentence_is_dropped()
    {
        var result = Assemble(null, Skill("Aide à la saisie des factures de tous les clients", "M0.0"), Skill("Excel avancé", "S1"));

        Assert.DoesNotContain(result.Document.Skills, skill => skill.StartsWith("Aide à", StringComparison.Ordinal));
        Assert.Equal("Excel avancé", result.Document.Skills[0]);
    }

    [Fact]
    public void UC069_R4_only_the_wrong_sentence_of_the_summary_is_removed()
    {
        var result = Assemble(new WrittenProfile("", "Aide-comptable en cabinet. J'ai géré la paie de 40 salariés. À l'aise avec Sage."));

        Assert.Equal("Aide-comptable en cabinet. À l'aise avec Sage.", result.Document.Summary);
        // Sans titre proposé, le poste de l'offre, sans la mention (H/F).
        Assert.Equal("Assistant comptable", result.Document.Identity.Headline);
    }

    [Fact]
    public void UC069_R5_the_review_corrects_a_line_or_brings_back_the_original()
    {
        var written = new WrittenCv(
            new WrittenProfile("Assistante comptable", "Comptable experte."),
            [Mission("Direction de la facturation", "M0.0"), Mission("Pilotage de la trésorerie", "M0.1"), Mission("la caisse", "M1.0")]);

        var claims = TailoringRules.Claims(Global, written, Offer.OfferTitle);
        // Une ligne recopiée telle quelle n'a rien à relire.
        Assert.Equal([TailoringRules.HeadlineClaim, TailoringRules.SummaryClaim, 0, 1], claims.Select(c => c.Index));
        Assert.Equal("je faisais les factures des clients, 300 par mois", claims[2].Source);

        var reviewed = TailoringRules.Correct(written, [new(TailoringRules.SummaryClaim, "Aide-comptable."), new(0, "Saisie des factures clients"), new(1, "")]);
        var cv = TailoringRules.Assemble(Global, reviewed, Offer).Document;

        Assert.Equal("Aide-comptable.", cv.Summary);
        Assert.Equal(["Saisie des factures clients", "les comptes avec la banque", "Préparation des déclarations de TVA"], cv.Experiences[0].Missions);
    }

    [Fact]
    public void UC069_R8_a_cv_that_hardly_changed_is_refused()
    {
        var sameProfile = TailoringRules.Assemble(
            Global with { Identity = Global.Identity with { Headline = "Assistant comptable" } },
            new WrittenCv(new WrittenProfile("Assistant comptable", ""), [Mission("Rapprochement bancaire", "M0.1")]), Offer);
        var onlyProfile = TailoringRules.Assemble(
            Global, new WrittenCv(new WrittenProfile("Assistante comptable", "Aide-comptable en cabinet."), []), Offer with { Confirmed = [] });
        var adapted = Assemble(new WrittenProfile("Assistante comptable", "Aide-comptable en cabinet."), Mission("Rapprochement bancaire", "M0.1"));

        Assert.Throws<TailoringUnchanged>(() => TailoringRules.EnsureAdapted(sameProfile));
        Assert.Throws<TailoringUnchanged>(() => TailoringRules.EnsureAdapted(onlyProfile));
        TailoringRules.EnsureAdapted(adapted);
    }
}

/// <summary>UC-069 : un texte revenu sans ses accents n'entre pas dans un CV.</summary>
public sealed class LostCharactersTests
{
    [Theory]
    [InlineData("Dveloppeur web junior", true)]
    [InlineData("Site d'une école mis  jour", true)]
    [InlineData("Développeur web junior", false)]
    [InlineData("Web developer for a school", false)]
    public void UC069_a_text_that_lost_its_accents_is_recognized(string written, bool damaged) =>
        Assert.Equal(damaged, LostCharacters.In("Développeur web, mise à jour du site d'une école", written));

    [Fact]
    public void UC069_a_long_french_text_without_any_accent_is_asked_again()
    {
        const string Flat = "Developpeur web pour une association de quartier, avec la mise a jour du site et des pages pour les parents et les enseignants du lycee";

        Assert.True(LostCharacters.HasNoAccents(Flat));
        Assert.False(LostCharacters.HasNoAccents(Flat.Replace("lycee", "lycée", StringComparison.Ordinal)));
        Assert.False(LostCharacters.HasNoAccents("Sage, Excel"));
    }
}