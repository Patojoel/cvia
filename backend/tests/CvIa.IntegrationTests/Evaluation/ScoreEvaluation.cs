using System.Globalization;
using System.Text;

using CvIa.Api.Cv;
using CvIa.Application.Cv.Ports;
using CvIa.Domain.Cv;
using CvIa.Infrastructure.Cv;
using CvIa.Infrastructure.Cv.Assistant;

using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace CvIa.IntegrationTests.Evaluation;

/// <summary>
/// Banc d'essai de UC-094 et UC-095 sur le vrai fournisseur, avec les 13 cas fictifs de la fiche. Échoue si l'ordre des scores n'est plus juste.
/// Jamais lancé avec la suite (Explicit) : <c>dotnet test --project tests/CvIa.IntegrationTests --filter-class "*ScoreEvaluation" -- --explicit only</c>.
/// L'offre gratuite de Gemini permet 15 appels par minute : les deux essais se lancent l'un après l'autre.
/// </summary>
public sealed class ScoreEvaluation
{
    private static readonly DateTimeOffset Now = new(2026, 12, 25, 9, 0, 0, TimeSpan.Zero);

    private static readonly CvTailorRequest Junior = Offer(
        "Assistant comptable", ["Saisir les factures", "Effectuer les rapprochements bancaires", "Préparer les déclarations fiscales"],
        ["Sage", "Excel", "Fiscalité", "Paie"], "BTS", "2 ans");

    private static readonly CvTailorRequest Senior = Junior with { Education = "Master", Experience = "10 ans" };

    private static readonly CvTailorRequest OtherWords = Junior with { Skills = ["Facturation", "Rapprochement de comptes", "Logiciel comptable"] };

    private static readonly CvTailorRequest Emergency = Offer(
        "Infirmier aux urgences", ["Accueillir et trier les patients", "Administrer les soins prescrits", "Tenir les dossiers de soins"],
        ["Triage", "Perfusion", "Travail de nuit"], "Diplôme d'État d'infirmier (bac+3)", "3 ans");

    private static readonly CvDocument Amina = Cv(
        "Comptable", "", [new CvExperience("Aide-comptable", "Cabinet Mbarga", "Douala", "2022-01", "2024-06", ["Factures clients sur Sage", "Rapprochements bancaires mensuels"])],
        ["Excel", "Sage"], "BTS Comptabilité", "2021");

    private static readonly CvDocument AminaAdapted = Amina with
    {
        Identity = Amina.Identity with { Headline = "Assistant comptable" },
        Summary = "Assistant comptable avec une expérience en cabinet : saisie des factures clients sur Sage et rapprochements bancaires.",
        Experiences = [Amina.Experiences[0] with { Missions = ["Saisie des factures clients sur Sage", "Rapprochements bancaires mensuels"] }],
        Skills = ["Sage", "Excel", "Facturation", "Rapprochements bancaires"],
    };

    private static readonly CvDocument Cook = Cv(
        "Assistant comptable", "", [new CvExperience("Cuisinier", "Le Wouri", "Douala", "2023-01", "2024-12", ["Préparer les plats"])],
        ["Sage", "Excel", "Fiscalité", "Paie"], "", "");

    private static readonly CvDocument Nurse = Cv(
        "Infirmière diplômée d'État", "Infirmière depuis huit ans en urgence et en pédiatrie, habituée aux gardes de nuit.",
        [
            new CvExperience("Infirmière aux urgences", "Hôpital Laquintinie", "Douala", "2018-03", "",
                ["Prise en charge des urgences vitales", "Encadrement des infirmiers stagiaires", "Tenue des dossiers de soins"]),
        ],
        ["Soins d'urgence", "Perfusion", "Triage", "Pédiatrie"], "Diplôme d'État d'infirmier, bac+3", "2017");

    private static readonly CvDocument NurseAdapted = Nurse with
    {
        Identity = Nurse.Identity with { Headline = "Infirmier aux urgences" },
        Summary = "Infirmier aux urgences depuis 2018 : accueil et triage des patients, soins, gardes de nuit.",
        Experiences =
        [
            Nurse.Experiences[0] with
            {
                Missions = ["Accueil et prise en charge des urgences vitales", "Encadrement des infirmiers stagiaires", "Tenue des dossiers de soins"],
            },
        ],
        Skills = ["Triage", "Perfusion", "Soins d'urgence", "Pédiatrie", "Travail de nuit"],
    };

    [Fact(Explicit = true)]
    public async Task The_score_facing_an_offer_follows_the_proofs()
    {
        var assistant = Assistant();
        var ct = TestContext.Current.CancellationToken;
        async Task<OfferGrid> GridOf(CvTailorRequest offer) => OfferGridRules.Keep(await assistant.ReadGrid(offer, ct));
        async Task<OfferScore> ScoreOf(OfferGrid grid, CvTailorRequest offer, CvDocument cv, OfferScore? before = null) =>
            OfferScoring.Judge(grid, await assistant.Judge(cv, grid, offer, withQuestions: before is null, ct), cv, Now, before);

        var (junior, senior) = (await GridOf(Junior), await GridOf(Senior));
        var (others, emergency) = (await GridOf(OtherWords), await GridOf(Emergency));
        var amina = await ScoreOf(junior, Junior, Amina);
        var cook = await ScoreOf(junior, Junior, Cook);
        var tooSenior = await ScoreOf(senior, Senior, Amina);
        var sameSkills = await ScoreOf(others, OtherWords, Amina);
        var adapted = await ScoreOf(junior, Junior, AminaAdapted, amina);
        var nurse = await ScoreOf(emergency, Emergency, Nurse);
        var nurseAdapted = await ScoreOf(emergency, Emergency, NurseAdapted, nurse);

        await Report("score-offre.md",
            ("aide-comptable, BTS et 2 ans", amina), ("le même, Master et 10 ans", tooSenior), ("cuisinier qui recopie les mots", cook),
            ("mêmes compétences, autres mots", sameSkills), ("aide-comptable, CV adapté", adapted), ("infirmière", nurse), ("infirmière, CV adapté", nurseAdapted));
        Assert.InRange(cook.Value(), 0, 30);
        Assert.InRange(amina.Value(), 50, 85);
        Assert.InRange(sameSkills.Value(), 55, 100);
        Assert.InRange(nurse.Value(), 60, 100);
        Assert.True(tooSenior.Value() <= amina.Value() - 15, "Un Master et 10 ans demandés doivent peser.");
        Assert.True(adapted.Value() >= amina.Value() && nurseAdapted.Value() >= nurse.Value(), "Adapter ne fait jamais baisser.");
    }

    private static readonly string[] GlobalCvNames = ["azerty", "résumé creux", "vague", "chauffeur précis", "infirmière"];

    [Fact(Explicit = true)]
    public async Task The_score_of_the_global_cv_follows_what_it_says()
    {
        const string junk = "azerty azerty";
        var nonsense = Cv(junk, junk, [new CvExperience(junk, junk, "", "2020", "2021", ["azerty 1", "azerty 2"])], ["a", "b", "c", "d", "e"], junk, "");
        var hollow = Amina with
        {
            Summary = "Personne sérieuse et motivée.",
            Experiences = [Amina.Experiences[0] with { Missions = ["Faire les factures", "Classer les pièces"] }],
        };
        var vague = Cv(
            "Polyvalent", "Jeune homme dynamique cherche emploi.", [new CvExperience("Employé", "Société X", "", "2022", "2023", ["Diverses taches", "Aider les collegue"])],
            ["Dynamique", "Sérieux", "Ponctuel", "Rigueur", "Motivé"], "Bac D", "2019");
        var driver = Cv(
            "Chauffeur poids lourd", "Chauffeur poids lourd, permis C et CE, 6 ans sur l'axe Douala-Yaoundé-Ngaoundéré.",
            [
                new CvExperience("Chauffeur", "Transports du Littoral", "Douala", "2018", "",
                    ["Transport de marchandises entre Douala et Ngaoundéré, 3 voyages par semaine", "Contrôle du camion avant chaque départ", "Remise des bons de livraison"]),
            ],
            ["Permis C et CE", "Mécanique de base", "Lecture de carte"], "CAP Mécanique", "2016");
        var assistant = Assistant();
        async Task<CvQuality> Rate(CvDocument cv) => CvQualityScoring.Rate(cv, await assistant.Review(cv, TestContext.Current.CancellationToken));

        var scores = await Task.WhenAll(new[] { nonsense, hollow, vague, driver, Nurse }.Select(Rate));

        var text = new StringBuilder();
        foreach (var (name, quality) in GlobalCvNames.Zip(scores))
        {
            text.AppendLine(CultureInfo.InvariantCulture, $"# {name} : {quality.Value()}");
            text.AppendLine(string.Join(", ", quality.Parts.Select(p => $"{p.Code} {p.Points}/{p.Max}")));
            text.AppendLine(string.Join("\n", quality.Weaknesses.Select(w => $"- {w.Code} ({w.Section}) {w.Text}")));
        }

        await File.WriteAllTextAsync(Path.Combine(Folder, "score-cv.md"), text.ToString(), TestContext.Current.CancellationToken);
        Assert.InRange(scores[0].Value(), 0, 30);
        Assert.InRange(scores[1].Value(), 40, 80);
        Assert.InRange(scores[2].Value(), 25, 60);
        Assert.InRange(scores[3].Value(), 80, 100);
        Assert.InRange(scores[4].Value(), 75, 100);
    }

    private static string Folder => Environment.GetEnvironmentVariable("EVAL_OUT") ?? Path.GetTempPath();

    private static async Task Report(string file, params (string Name, OfferScore Score)[] scores)
    {
        var text = new StringBuilder();
        foreach (var (name, score) in scores)
        {
            text.AppendLine(CultureInfo.InvariantCulture, $"# {name} : {score.Value()} ({string.Join(", ", score.Parts().Select(p => $"{p.Code} {p.Points}/{p.Max}"))})");
            foreach (var d in score.Demands)
            {
                text.AppendLine(CultureInfo.InvariantCulture, $"- {d.Level} {(d.IsEssential ? "!" : " ")} {d.Kind} « {d.Label} » : {(d.IsFound ? d.Proof : $"{d.Question} | {d.Statement} | {d.HelpStatement}")}");
            }

            text.AppendLine(CultureInfo.InvariantCulture, $"- {score.Experience} {score.Diploma}");
        }

        await File.WriteAllTextAsync(Path.Combine(Folder, file), text.ToString(), TestContext.Current.CancellationToken);
    }

    private static ChatClientCvAssistant Assistant()
    {
        var key = new ConfigurationBuilder().AddUserSecrets(typeof(TailoredCvsEndpoints).Assembly).Build()["Ai:Gemini:ApiKey"];
        Assert.SkipWhen(string.IsNullOrWhiteSpace(key), "Aucune clé Gemini.");
        var client = CvServiceCollectionExtensions.GeminiClient(new GeminiOptions { ApiKey = key })!;
        return new ChatClientCvAssistant(client.AsIChatClient(new GeminiOptions().Model), new GeminiOptions().Model, new CvIa.IntegrationTests.Infrastructure.RecordingAiCallLog(), new CvIa.IntegrationTests.Infrastructure.FixedPrompts(), NullLogger<ChatClientCvAssistant>.Instance);
    }

    private static CvTailorRequest Offer(string title, string[] missions, string[] skills, string education, string experience) =>
        new(title, "Groupe Wouri", missions, skills, education, experience, "fr") { CvLanguage = "fr" };

    private static CvDocument Cv(string title, string summary, CvExperience[] jobs, string[] skills, string degree, string year) => CvDocument.Empty with
    {
        Identity = new CvIdentity("Prénom Nom", title, "Douala", "+237600000000", ""),
        Summary = summary,
        Experiences = jobs,
        Skills = skills,
        Educations = degree.Length == 0 ? [] : [new CvEducation(degree, "Douala", "Douala", year)],
        Languages = [new CvLanguage("Français", "Courant")],
    };
}