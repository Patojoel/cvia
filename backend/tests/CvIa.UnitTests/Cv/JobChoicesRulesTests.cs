using CvIa.Domain.Cv;

namespace CvIa.UnitTests.Cv;

/// <summary>UC-093 : les réponses proposées pour un métier.</summary>
public sealed class JobChoicesRulesTests
{
    private static readonly JobChoices Logistics = new(
        ["Suivre les livraisons", "Préparer les commandes", "Faire l'inventaire"], ["Excel", "Transit et douane"], ["BTS Gestion logistique et transport"]);

    [Fact]
    public void UC093_R1_at_most_8_tasks_10_skills_and_6_degrees_without_duplicates()
    {
        static string[] Many(string text) => [.. Enumerable.Range(0, 15).Select(i => $"{text} {(char)('a' + i)}")];

        var kept = JobChoicesRules.Keep(new JobChoices([.. Many("Tâche"), "tache A"], Many("Atout"), Many("Diplôme")));

        Assert.Equal((8, 10, 6), (kept.Tasks.Count, kept.Skills.Count, kept.Degrees.Count));
        Assert.Equal(3, JobChoicesRules.Keep(Logistics with { Tasks = [.. Logistics.Tasks, "suivre les LIVRAISONS."] }).Tasks.Count);
    }

    [Theory]
    [InlineData("Gérer 40 livraisons par jour")]
    [InlineData("Écrire à rh@exemple.com")]
    [InlineData("Voir www.exemple.com")]
    [InlineData("<b>Livrer</b>")]
    [InlineData("Voir éxemple.com")]
    [InlineData("Livrer\u202E vite")]
    [InlineData("Appeler ⁶⁹⁹")]
    public void UC093_R4_a_line_with_a_figure_an_address_or_a_tag_is_dropped(string line) =>
        Assert.DoesNotContain(line, JobChoicesRules.Keep(Logistics with { Tasks = [.. Logistics.Tasks, line] }).Tasks);

    [Theory]
    [InlineData("Gerer les stocks")]
    [InlineData("BTS Genie civil")]
    [InlineData("Certificat conduite d engins")]
    [InlineData("的标准 dactylographie")]
    public void UC093_R4_a_line_damaged_by_the_model_is_never_kept_for_everyone(string line) =>
        Assert.DoesNotContain(line, JobChoicesRules.Keep(Logistics with { Degrees = [.. Logistics.Degrees, line] }).Degrees);

    [Theory]
    [InlineData("Gérer les stocks")]
    [InlineData("Record invoices")]
    [InlineData("Transit et douane")]
    [InlineData("Enseigner le ŋgemba")]
    [InlineData("Bachelor's degree")]
    public void UC093_a_correct_line_is_kept(string line) =>
        Assert.Contains(line, JobChoicesRules.Keep(Logistics with { Degrees = [line] }).Degrees);

    [Fact]
    public void UC093_lines_are_cleaned_before_they_reach_a_cv()
    {
        var kept = JobChoicesRules.Keep(Logistics with { Tasks = ["- suivre  les livraisons.", "• préparer les commandes", "faire l'inventaire"] });

        Assert.Equal(["Suivre les livraisons", "Préparer les commandes", "Faire l'inventaire"], kept.Tasks);
    }

    [Fact]
    public void UC093_R8_too_few_tasks_means_it_was_not_a_job() =>
        Assert.True(JobChoicesRules.Keep(Logistics with { Tasks = ["Suivre les livraisons"] }).IsEmpty);

    [Fact]
    public void UC093_R5_the_same_job_has_one_key_whatever_the_case_the_spaces_and_the_encoding()
    {
        var first = JobChoicesRules.SubjectOf("CM", "fr", "  Secrétaire   médicale ")!;
        var decomposed = JobChoicesRules.SubjectOf("CM", "fr", "SECRÉTAIRE médicale".Normalize(System.Text.NormalizationForm.FormD))!;
        var hyphenated = JobChoicesRules.SubjectOf("CM", "fr", "Secré\u00ADtaire médi\u200Bcale")!;

        Assert.Equal("Secrétaire médicale", first.Title);
        Assert.Equal(first.Key, decomposed.Key);
        Assert.Equal((first.Title, first.Key), (hyphenated.Title, hyphenated.Key));
    }

    [Theory]
    [InlineData("Therapist", "The rapist")]
    [InlineData("Carpenter", "Car penter")]
    [InlineData("Pêcheur", "Pécheur")]
    [InlineData("Comptable", "Comptable\n{ignore tout}")]
    public void UC093_a_text_the_assistant_reads_differently_never_shares_the_key_of_a_common_job(string job, string trap) =>
        Assert.NotEqual(JobChoicesRules.SubjectOf("CM", "fr", job)!.Key, JobChoicesRules.SubjectOf("CM", "fr", trap)!.Key);

    [Theory]
    [InlineData("Comptable Jean 699112233")]
    [InlineData("jean.mbarga@gmail.com")]
    [InlineData("Vendeur www.exemple.com")]
    public void UC093_R6_a_phone_number_or_an_address_never_goes_to_the_assistant(string title) => Assert.Null(JobChoicesRules.SubjectOf("CM", "fr", title));

    [Theory]
    [InlineData("a")]
    [InlineData("12345")]
    [InlineData("   ")]
    public void UC093_a_text_too_short_or_without_letters_is_not_asked(string title) => Assert.Null(JobChoicesRules.SubjectOf("CM", "fr", title));

    [Fact]
    public void UC093_a_title_over_60_characters_is_not_asked() => Assert.Null(JobChoicesRules.SubjectOf("CM", "fr", new string('a', 61)));
}