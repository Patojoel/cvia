using System.Diagnostics;
using System.Globalization;
using System.Text;

using CvIa.Api.Cv;
using CvIa.Application.Cv.Ports;
using CvIa.Domain.Cv;
using CvIa.Domain.JobOffers;
using CvIa.Infrastructure.Cv;
using CvIa.Infrastructure.Cv.Assistant;

using Google.GenAI;

using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace CvIa.IntegrationTests.Evaluation;

/// <summary>
/// Banc d'essai de UC-068 et UC-069 sur le vrai fournisseur, avec des CV et des offres fictifs. Jamais lancé avec la suite (Explicit) :
/// <c>EVAL_MODELS=gemini-3.5-flash-lite EVAL_OUT=/chemin dotnet test --project tests/CvIa.IntegrationTests --filter-class "*TailoringEvaluation" -- --explicit only</c>.
/// La clé vient des user-secrets de l'API ; elle n'est ni affichée ni écrite.
/// </summary>
public sealed class TailoringEvaluation
{
    private sealed record Case(string Name, CvDocument Cv, JobOfferSheet Offer, string Language);

    private static readonly Case[] Cases =
    [
        new("Aide-comptable (fr) vers assistant comptable (fr)",
            CvDocument.Empty with
            {
                Identity = new CvIdentity("Amina Ngo", "Comptable", "Douala", "", ""),
                Summary = "Personne sérieuse et motivée.",
                Experiences =
                [
                    new CvExperience("Aide-comptable", "Cabinet Mbarga", "Douala", "2022-01", "2024-06",
                        ["Je faisais les factures des clients sur sage, environ 300 par mois", "Les comptes avec la banque tous les mois", "je classais les pièces"]),
                    new CvExperience("Caissière", "Supérette Exemple", "Douala", "2020-01", "2021-12", ["la caisse", "Accueil des client"]),
                ],
                Educations = [new CvEducation("Baccalauréat", "Lycée de New-Bell", "Douala", "2018"), new CvEducation("BTS Comptabilité", "IUT de Douala", "Douala", "2021")],
                Skills = ["Accueil", "Excel", "Sage"],
                Languages = [new CvLanguage("Français", "Courant"), new CvLanguage("Anglais", "Notions")],
                Projects = [new CvProject("Tontine du quartier", "je tenais le cahier des cotisations")],
                Interests = ["Lecture"],
            },
            new JobOfferSheet("Assistant(e) comptable (H/F)", "Groupe Wouri", "Douala", "cdi",
                ["Saisir les factures clients et fournisseurs", "Effectuer les rapprochements bancaires", "Préparer les déclarations fiscales", "Participer à la paie", "Suivre les stocks"],
                ["Sage", "Excel", "Fiscalité", "Paie"], "BTS comptabilité", "2 ans", "fr", null), "fr"),
        new("Cashier (en) vers développeur web (fr)",
            CvDocument.Empty with
            {
                Identity = new CvIdentity("Brice Talla", "Cashier", "Buea", "", ""),
                Experiences =
                [
                    new CvExperience("Cashier", "Boutique Exemple", "Buea", "2022", "", ["Handled cash and card payments", "Served about 80 customers a day", "Trained new cashiers"]),
                    new CvExperience("Intern", "Buea Digital Hub", "Buea", "2021", "2021", ["helped to update the website of a school with WordPress"]),
                ],
                Educations = [new CvEducation("HND Software Engineering", "HTTTC Kumba", "Kumba", "2021")],
                Skills = ["Customer service", "Cash handling", "Teamwork", "WordPress", "HTML", "Point of sale"],
                Languages = [new CvLanguage("English", "Fluent"), new CvLanguage("French", "Intermediate")],
            },
            new JobOfferSheet("Développeur web junior", "Studio Exemple", "Yaoundé", "cdd",
                ["Développer et maintenir des sites web", "Corriger les anomalies", "Travailler avec les designers", "Écrire des tests"],
                ["HTML", "CSS", "JavaScript", "PHP", "Git", "WordPress"], "Bac+2 informatique", "", "fr", null), "fr"),
        new("Commercial (fr) vers Sales representative (en)",
            CvDocument.Empty with
            {
                Identity = new CvIdentity("Paul Essomba", "Commercial terrain", "Yaoundé", "", ""),
                Summary = "Commercial depuis 2019 dans la distribution.",
                Experiences =
                [
                    new CvExperience("Commercial terrain", "Brasseries du Centre", "Yaoundé", "2019-03", "",
                        ["Visite de 25 points de vente par semaine", "Prise de commandes et suivi des livraisons", "Négociation avec les grossistes", "Déclaration de la TVA du dépôt avec le comptable"]),
                ],
                Educations = [new CvEducation("Licence en gestion commerciale", "Université de Yaoundé II", "Yaoundé", "2018")],
                Skills = ["Négociation", "Prospection", "Excel", "Permis B"],
                Languages = [new CvLanguage("Français", "Langue maternelle"), new CvLanguage("Anglais", "Courant")],
                Volunteering = [new CvVolunteering("Trésorier", "Association des jeunes d'Essos", "je gérais les cotisations")],
                Interests = ["Football", "Lecture"],
            },
            new JobOfferSheet("Sales Representative (M/F)", "Savanna Foods", "Limbe", "cdi",
                ["Visit retail outlets and take orders", "Negotiate with wholesalers", "Report weekly sales in the CRM", "Recruit new customers"],
                ["Negotiation", "Prospecting", "CRM", "Reporting", "Driving licence"], "Degree in business", "3 years", "en", null), "en"),
    ];

    [Fact(Explicit = true)]
    public async Task Adapts_every_section_without_inventing()
    {
        var key = new ConfigurationBuilder().AddUserSecrets(typeof(TailoredCvsEndpoints).Assembly).Build()["Ai:Gemini:ApiKey"];
        Assert.SkipWhen(string.IsNullOrWhiteSpace(key), "Aucune clé Gemini.");
        var client = CvServiceCollectionExtensions.GeminiClient(new GeminiOptions { ApiKey = key })!;
        var models = (Environment.GetEnvironmentVariable("EVAL_MODELS") ?? new GeminiOptions().Model).Split(',');

        // EVAL_CASE=0 : un seul cas, pour rester sous le quota par minute de l'offre gratuite.
        var cases = int.TryParse(Environment.GetEnvironmentVariable("EVAL_CASE"), CultureInfo.InvariantCulture, out var only) ? [Cases[only]] : Cases;
        var reports = await Task.WhenAll(models.SelectMany(model => cases.Select(c => Report(client, model, c))));

        await File.WriteAllTextAsync(
            Environment.GetEnvironmentVariable("EVAL_OUT") ?? Path.Combine(Path.GetTempPath(), "cvia-eval.md"), string.Join("\n\n", reports),
            TestContext.Current.CancellationToken);
    }

    /// <summary>Note la durée et l'erreur de chaque appel, et limite la réflexion des modèles qui en ont une.</summary>
    private sealed class Watched(IChatClient inner, StringBuilder text) : DelegatingChatClient(inner)
    {
        public override async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                var response = await base.GetResponseAsync(messages, options, cancellationToken);
                text.AppendLine(CultureInfo.InvariantCulture, $"  appel : {watch.Elapsed.TotalSeconds:0.0} s, {response.Usage?.InputTokenCount} lus, {response.Usage?.OutputTokenCount} écrits, {response.Usage?.ReasoningTokenCount} réflexion");
                return response;
            }
            catch (Exception error)
            {
                text.AppendLine(CultureInfo.InvariantCulture, $"  appel en échec après {watch.Elapsed.TotalSeconds:0.0} s : {error.GetType().Name} {error.Message[..Math.Min(300, error.Message.Length)]}");
                throw;
            }
        }
    }

    private static async Task<string> Report(Client client, string model, Case c)
    {
        var ct = TestContext.Current.CancellationToken;
        var text = new StringBuilder($"# {model} : {c.Name}\n");
        try
        {
            using var chat = new Watched(client.AsIChatClient(model), text);
            var assistant = new ChatClientCvAssistant(chat, new GeminiOptions().Model, new CvIa.IntegrationTests.Infrastructure.RecordingAiCallLog(), new CvIa.IntegrationTests.Infrastructure.FixedPrompts(), NullLogger<ChatClientCvAssistant>.Instance);
            var request = new CvTailorRequest(c.Offer.Title, c.Offer.Company, c.Offer.Missions, c.Offer.Skills, c.Offer.Education, c.Offer.Experience, c.Language)
            {
                CvLanguage = CvLanguages.Of(c.Cv, c.Language),
            };
            var watch = Stopwatch.StartNew();
            var comparison = OfferComparison.Request(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), "eval", DateTimeOffset.UnixEpoch);
            var grid = OfferGridRules.Keep(await assistant.ReadGrid(request, ct));
            async Task<OfferScore> ScoreOf(CvDocument document, OfferScore? before) =>
                OfferScoring.Judge(grid, await assistant.Judge(document, grid, request, withQuestions: before is null, ct), document, TimeProvider.System.GetUtcNow(), before);
            comparison.Fill(await ScoreOf(c.Cv, before: null));
            text.AppendLine(CultureInfo.InvariantCulture, $"Comparaison en {watch.Elapsed.TotalSeconds:0.0} s, loin : {comparison.IsFar}");
            foreach (var d in comparison.Demands!)
            {
                text.AppendLine(d.IsFound ? $"- OK {d.Label} ({d.FoundIn} {d.FoundAt})" : $"- ?? {d.Label} | {d.Question} | {d.Statement} | {d.HelpStatement}");
            }

            // Le candidat répond « un peu » à la première question, « jamais » aux autres.
            var asked = comparison.Demands.Where(d => !d.IsFound).ToList();
            var added = comparison.Answer(asked.Select((d, i) => new GivenAnswer(d.Label, i == 0 ? "some" : "never", i == 0 ? c.Cv.Experiences[0].Company : "", i == 0 ? d.HelpStatement : "")).ToList(), c.Cv, DateTimeOffset.UnixEpoch);
            var cv = OfferComparison.AddAnswersTo(c.Cv, added);
            request = request with { Demands = comparison.Demands.Select(d => d.Label).ToList(), Absent = comparison.Absent };
            var context = new TailoringContext(c.Offer.Title, request.Demands, request.Absent, comparison.Confirmed);

            watch.Restart();
            var written = new WrittenCv(await assistant.TailorProfile(cv, request, ct), await assistant.TailorLines(cv, TailoringSteps.Experiences, request, ct));
            written = written with { Lines = [.. written.Lines, .. await assistant.TailorLines(cv, TailoringSteps.Skills, request, ct)] };
            var claims = TailoringRules.Claims(cv, written, c.Offer.Title);
            var corrections = await assistant.CheckLines(claims, c.Language, ct);
            text.AppendLine(CultureInfo.InvariantCulture, $"Adaptation en {watch.Elapsed.TotalSeconds:0.0} s ; {written.Lines.Count} lignes, {corrections.Count} corrections");
            foreach (var fix in corrections)
            {
                text.AppendLine(CultureInfo.InvariantCulture, $"  relu [{fix.Index}] « {claims.FirstOrDefault(x => x.Index == fix.Index)?.Text} » devient « {fix.Text} »");
            }

            var result = TailoringRules.Assemble(cv, TailoringRules.Correct(written, corrections), context);
            var after = await ScoreOf(result.Document, comparison.Score!.With(comparison.Answers));
            text.AppendLine(CultureInfo.InvariantCulture, $"Score {comparison.Score.Value()} puis {after.Value()} ; {result.Changes.Count} changements");
            foreach (var change in result.Changes)
            {
                text.AppendLine(CultureInfo.InvariantCulture, $"  {change.Section}[{change.Entry}] {string.Join(" / ", change.Before)}\n     => {string.Join(" / ", change.After)}   ({change.Demand ?? change.Answer ?? "-"})");
            }

            TailoringRules.EnsureAdapted(result);
        }
        catch (Exception error)
        {
            text.AppendLine(CultureInfo.InvariantCulture, $"ÉCHEC {error.GetType().Name}");
        }

        return text.ToString();
    }
}