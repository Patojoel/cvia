using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.UnitTests.Cv;

/// <summary>UC-097 : ce qui se traduit, ce qui ne change jamais, et ce qui est refusé. CV fictif.</summary>
public sealed class CvTranslationTests
{
    private static readonly CvDocument Awa = CvDocument.Empty with
    {
        Identity = new CvIdentity("Awa Ngono", "Comptable", "Douala", "699000000", "awa@exemple.test", "1998-04-12", "Camerounaise", ""),
        Summary = "Comptable avec 3 ans d'expérience dans les PME.",
        Experiences =
        [
            new CvExperience("Aide-comptable", "Société Exemple", "Douala", "2021-01", "", ["Saisie des 200 factures du mois", "Suivi de la caisse"]),
        ],
        Educations = [new CvEducation("Licence en comptabilité", "Université Exemple", "Douala", "2020")],
        Skills = ["Rapprochement bancaire", "Sage"],
        Languages = [new CvLanguage("Français", "Courant")],
    };

    private static readonly string[] English =
    [
        "Accountant", "Douala", "Cameroonian", "Accountant with 3 years of experience in the SME sector.", "Accounting assistant", "Douala",
        "Entry of the 200 invoices of the month", "Follow-up of the cash desk", "Bachelor's degree in accounting (Licence)", "Douala",
        "Bank reconciliation", "Sage", "French", "Fluent",
    ];

    private static readonly string[] Private = ["Awa", "Société Exemple", "Université", "699", "awa@", "1998"];

    [Fact]
    public void UC097_R2_the_facts_stay_and_the_texts_are_translated()
    {
        var translated = CvTranslationRules.Apply(Awa, Translated(English), "en");

        Assert.Equal(Awa.Identity with { Headline = "Accountant", Nationality = "Cameroonian" }, translated.Identity);
        var job = Assert.Single(translated.Experiences);
        Assert.Equal(("Accounting assistant", "Société Exemple", "2021-01", ""), (job.Title, job.Company, job.Start, job.End));
        Assert.Equal(["Entry of the 200 invoices of the month", "Follow-up of the cash desk"], job.Missions);
        Assert.Equal(new CvEducation("Bachelor's degree in accounting (Licence)", "Université Exemple", "Douala", "2020"), Assert.Single(translated.Educations));
        Assert.Equal(["Bank reconciliation", "Sage"], translated.Skills);
        Assert.Equal(new CvLanguage("French", "Fluent"), Assert.Single(translated.Languages));
    }

    [Fact]
    public void UC097_the_assistant_never_receives_the_name_the_employer_nor_the_contacts()
    {
        var texts = string.Join('\n', CvTranslationRules.TextsOf(Awa).Select(text => text.Text));

        Assert.All(Private, fact => Assert.DoesNotContain(fact, texts, StringComparison.Ordinal));
    }

    [Fact]
    public void UC097_R2_a_missing_text_or_a_changed_number_is_asked_again()
    {
        var written = Translated(English)
            .Select(text => text.Index switch
            {
                3 => text with { Text = "Accountant with 5 years of experience." },
                6 => text with { Text = "Entry of the invoices of the month" },
                _ => text,
            })
            .Where(text => text.Index != 11)
            .ToList();

        Assert.Equal([3, 6, 11], CvTranslationRules.Unfaithful(Awa, written, allowsLostNumbers: false).Select(text => text.Index));
        // À la seconde lecture, « 3e » peut devenir « third » ; un nombre ajouté reste refusé.
        Assert.Equal([3, 11], CvTranslationRules.Unfaithful(Awa, written, allowsLostNumbers: true).Select(text => text.Index));
    }

    [Fact]
    public void UC097_R2_an_invented_number_refuses_the_whole_translation()
    {
        var written = Translated(English).Select(text => text.Index == 7 ? text with { Text = "Follow-up of 12 cash desks" } : text).ToList();

        Assert.Throws<AiOutputRejected>(() => CvTranslationRules.Apply(Awa, written, "en"));
    }

    [Fact]
    public void UC097_a_text_left_in_french_or_too_long_is_refused()
    {
        var untouched = CvTranslationRules.TextsOf(Awa).Select(text => new TranslatedText(text.Index, text.Text)).ToList();
        Assert.Throws<AiOutputRejected>(() => CvTranslationRules.Apply(Awa, untouched, "en"));

        var tooLong = Translated(English).Select(text => text.Index == 3 ? text with { Text = new string('a', 2_001) } : text).ToList();
        Assert.Throws<AiOutputRejected>(() => CvTranslationRules.Apply(Awa, tooLong, "en"));
    }

    [Fact]
    public void UC097_a_degree_that_no_longer_fits_loses_its_explanation()
    {
        var degree = $"Licence {string.Join(' ', Enumerable.Repeat("comptabilité", 8))}";
        var cv = Awa with { Educations = [Awa.Educations[0] with { Degree = degree }] };
        var written = Translated(English).Select(text => text.Index == 8 ? text with { Text = $"{degree} (three-year university degree)" } : text).ToList();

        Assert.Equal(degree, Assert.Single(CvTranslationRules.Apply(cv, written, "en").Educations).Degree);
    }

    /// <summary>R4 : l'assistant ne glisse ni employeur, ni diplôme, ni outil, ni lien, ni durée.</summary>
    [Theory]
    [InlineData(3, "Accountant with 3 years of experience in the SME sector, formerly with Orange and Deloitte.")]
    [InlineData(3, "Accountant with 3 years of experience in the SME sector, see exemple.com for the details.")]
    [InlineData(5, "Douala (Harvard)")]
    [InlineData(6, "Entry of the 200 invoices of the month with SAP")]
    [InlineData(7, "Follow-up of the cash desk for twenty years")]
    [InlineData(8, "Master of Finance")]
    [InlineData(8, "Accounting degree (Harvard)")]
    public void UC097_R4_an_added_fact_refuses_the_translation(int index, string added)
    {
        var written = Translated(English).Select(text => text.Index == index ? text with { Text = added } : text).ToList();

        Assert.Equal(index, Assert.Single(CvTranslationRules.Unfaithful(Awa, written, allowsLostNumbers: true)).Index);
        Assert.Throws<AiOutputRejected>(() => CvTranslationRules.Apply(Awa, written, "en"));
    }

    [Theory]
    [InlineData("Suivi des dossiers du Ministère des Finances", "Follow-up of files for the Ministry of Finance")]
    [InlineData("Accueil des clients francophones et anglophones", "Welcomed French and English speaking customers")]
    [InlineData("Déclaration de la TVA", "Declaration of VAT")]
    [InlineData("Gestion des stocks depuis dix ans", "Stock management for ten years")]
    public void UC097_a_faithful_sentence_is_kept(string source, string written)
    {
        var cv = CvDocument.Empty with { Experiences = [new CvExperience("", "", "", "", "", [source])] };

        Assert.Empty(CvTranslationRules.Unfaithful(cv, [new TranslatedText(0, written)], allowsLostNumbers: false));
    }

    [Theory]
    [InlineData("Comptable · Sotrac", "en", "Comptable · Sotrac (EN)")]
    [InlineData("Comptable · Sotrac (EN)", "fr", "Comptable · Sotrac (FR)")]
    [InlineData("", "en", "CV (EN)")]
    public void UC097_R3_the_title_says_the_language(string title, string language, string expected) =>
        Assert.Equal(expected, CvTranslationRules.TitleOf(title, language));

    [Fact]
    public void UC097_R3_a_long_title_keeps_its_language() =>
        Assert.Equal(new string('a', 55) + " (EN)", CvTranslationRules.TitleOf(new string('a', 60), "en"));

    [Fact]
    public void UC097_R4_a_cv_already_in_the_language_is_refused()
    {
        Assert.Equal("en", CvTranslationRules.CheckLanguage("fr", "en"));
        Assert.Throws<CvAlreadyInLanguage>(() => CvTranslationRules.CheckLanguage("en", "en"));
        Assert.Throws<TailoredCvLanguageInvalid>(() => CvTranslationRules.CheckLanguage("fr", "de"));
    }

    [Fact]
    public void UC097_R6_the_global_cv_only_updates_what_is_not_translated()
    {
        var english = CvTranslationRules.Apply(Awa, Translated(English), "en");
        Assert.False(TailoredCvRules.NeedsRefresh(Awa, english));

        var updated = Awa with
        {
            Identity = Awa.Identity with { Phone = "677000000", City = "Yaoundé" },
            Skills = [.. Awa.Skills, "Fiscalité"],
            Experiences = [Awa.Experiences[0] with { End = "2026-11" }],
        };
        Assert.True(TailoredCvRules.NeedsRefresh(updated, english));
        var refreshed = TailoredCvRules.Refresh(updated, english);

        Assert.Equal("677000000", refreshed.Identity.Phone);
        Assert.Equal("2026-11", refreshed.Experiences[0].End);
        Assert.Equal(["Bank reconciliation", "Sage"], refreshed.Skills);
        Assert.Equal("Accountant", refreshed.Identity.Headline);
    }

    private static List<TranslatedText> Translated(IReadOnlyList<string> texts) => texts.Select((text, i) => new TranslatedText(i, text)).ToList();
}