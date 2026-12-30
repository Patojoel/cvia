using System.Text.Json;
using System.Text.Json.Nodes;

using CvIa.Application.Ai.Ports;
using CvIa.Application.Cv;
using CvIa.Application.Cv.Ports;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;
using CvIa.Infrastructure.Ai;

using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace CvIa.Infrastructure.Cv.Assistant;

/// <summary>
/// L'assistant sur un vrai modèle (<see cref="IChatClient"/> : Gemini aujourd'hui). Sortie JSON imposée par schéma puis relue
/// (<see cref="CvDocumentRules"/>, R7) ; contrôle anti-invention (<see cref="CvFacts"/>, R5). Une panne du fournisseur devient
/// <see cref="AiUnavailable"/>, une réponse hors format <see cref="AiOutputRejected"/>.
/// </summary>
internal sealed partial class ChatClientCvAssistant(
    IChatClient chat, string model, IAiCallLog calls, IActivePrompts prompts, ILogger<ChatClientCvAssistant> logger) : ICvAssistant
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static readonly ChatResponseFormatJson LinesFormat = SchemaOf<LinesOutput>("lines");
    private static readonly ChatResponseFormatJson DocumentFormat = DocumentSchema();
    private static readonly ChatResponseFormatJson ComposeFormat = SchemaOf<ComposeOutput>("composed_cv");
    private static readonly ChatResponseFormatJson ImproveFormat = SchemaOf<ImproveOutput>("improved_sections");
    private static readonly ChatResponseFormatJson GridFormat = SchemaOf<GridOutput>("offer_grid");
    private static readonly ChatResponseFormatJson JudgeFormat = SchemaOf<JudgeOutput>("offer_verdicts");
    private static readonly ChatResponseFormatJson ReviewFormat = SchemaOf<ReviewOutput>("cv_review");
    private static readonly ChatResponseFormatJson RankFormat = SchemaOf<RankOutput>("offer_ranking");
    private static readonly ChatResponseFormatJson ProfileFormat = SchemaOf<WrittenProfile>("cv_profile");
    private static readonly ChatResponseFormatJson TailoredLinesFormat = SchemaOf<TailoredLinesOutput>("cv_lines");
    /// <summary>UC-096 : ce qu'on lit de chaque annonce pour la ranger.</summary>
    private const int RankedText = 1500;

    /// <summary>UC-093 : trois listes courtes ; un titre qui demanderait un long texte ne coûte pas plus.</summary>
    private const int JobChoicesTokens = 1500;

    private static readonly ChatResponseFormatJson JobChoicesFormat = SchemaOf<JobChoicesOutput>("job_choices");
    private static readonly ChatResponseFormatJson CheckFormat = SchemaOf<CheckOutput>("corrections");
    /// <summary>Réflexion du modèle comprise : assez pour le plus long des CV, pas pour une réponse sans fin.</summary>
    private const int MaxOutputTokens = 24_576;

    /// <summary>UC-102 : 1 200 caractères au plus. Une réponse sans fin ne coûte pas plus que ce que paie le candidat.</summary>
    private const int ProjectTokens = 1500;

    private static readonly ChatResponseFormatJson MessageFormat = SchemaOf<WrittenOfferMessage>("application_message");
    private static readonly ChatResponseFormatJson TranslateFormat = SchemaOf<TranslateOutput>("translated_texts");

    public async Task<IReadOnlyList<string>> Rewrite(string text, RewriteKind kind, string language, CancellationToken cancellationToken)
    {
        return await Ask(
            AiActions.Rewrite, CvAssistantPrompts.Rewrite(kind == RewriteKind.Summary, language), [Data(text)], LinesFormat,
            answer => Parse<LinesOutput>(answer).Lines.Select(line => line.Trim()).Where(line => line.Length > 0).ToList(),
            cancellationToken, invents: lines => CvFacts.AddsNumbers(text, string.Join("\n", lines)));
    }

    public async Task<string> Transcribe(byte[] audio, string contentType, string language, CancellationToken cancellationToken) =>
        (await Ask(
            AiActions.Transcribe, CvAssistantPrompts.Transcribe(language), [new DataContent(audio, contentType)], null, Text,
            cancellationToken)).Trim();

    public async Task<CvDocument> Read(CvSource source, CancellationToken cancellationToken)
    {
        AIContent content = source.Image is { } image
            ? new DataContent(image, source.ImageContentType ?? "image/jpeg")
            : Data(source.Text ?? "");
        return await Ask(
            AiActions.Read, CvAssistantPrompts.Read, [content], DocumentFormat, answer => Valid(Parse<CvDocument>(answer) with { Links = [] }), cancellationToken,
            invents: document => source.Text is { } text && CvFacts.InventsFacts(text, document));
    }

    public async Task<CvDocument> Compose(CvDocument answers, CancellationToken cancellationToken)
    {
        return await Ask(
            AiActions.Compose, CvAssistantPrompts.Compose, [Cv(answers)], ComposeFormat,
            answer =>
            {
                var output = Parse<ComposeOutput>(answer);
                return Valid(CvFacts.KeepFacts(answers, output.Summary, output.Experiences.Select(e => e.Missions).ToList()));
            },
            cancellationToken);
    }

    public async Task<IReadOnlyList<CvDocument>> Improve(CvDocument cv, CvImproveRequest request, CancellationToken cancellationToken)
    {
        var codes = request.Sections.Select(CvImprovementRules.Code).ToList();
        var source = JsonSerializer.Serialize(
            new ImprovedSections(
                cv.Identity.Headline, cv.Summary, cv.Skills, cv.Projects.Select(p => p.Description).ToList(),
                cv.Volunteering.Select(v => v.Description).ToList(), cv.Interests),
            Json);
        var instruction = new TextContent(
            $"<consigne>\n{request.Instruction.Replace("</consigne>", "", StringComparison.OrdinalIgnoreCase)}\n</consigne>");
        var output = await Ask(
            AiActions.Improve, CvAssistantPrompts.Improve(codes, request.Tone, request.Language), [Data(source), instruction], ImproveFormat,
            Parse<ImproveOutput>, cancellationToken);
        return output.Variants.Select(variant => cv with
        {
            Identity = cv.Identity with { Headline = variant.Headline ?? "" },
            Summary = variant.Summary ?? "",
            Skills = variant.Skills ?? [],
            Projects = Describe(cv.Projects, variant.Projects, (p, d) => p with { Description = d }),
            Volunteering = Describe(cv.Volunteering, variant.Volunteering, (v, d) => v with { Description = d }),
            Interests = variant.Interests ?? [],
        }).ToList();
    }

    public async Task<JobChoices> SuggestForJob(JobChoicesSubject subject, CancellationToken cancellationToken)
    {
        var output = await AskIntact(
            AiActions.JobChoices, subject.Language, CvAssistantPrompts.SuggestForJob(subject.Language, subject.CountryCode),
            [Data(subject.Title)], JobChoicesFormat, Parse<JobChoicesOutput>, cancellationToken, maxTokens: JobChoicesTokens);
        return new JobChoices(output.Tasks ?? [], output.Skills ?? [], output.Degrees ?? []);
    }

    public async Task<OfferGrid> ReadGrid(CvTailorRequest request, CancellationToken cancellationToken)
    {
        var output = await AskIntact(
            AiActions.OfferGrid, request.CvLanguage, CvAssistantPrompts.ReadGrid(request.CvLanguage), [Offer(request)], GridFormat,
            Parse<GridOutput>, cancellationToken);
        return new OfferGrid(
            (output.Demands ?? []).Select(d => new GridDemand(d.Label ?? "", d.Wording ?? "", d.Kind ?? "", d.Essential)).ToList(),
            output.Years, output.DiplomaLevel, output.DiplomaField ?? "");
    }

    public async Task<OfferJudgement> Judge(
        CvDocument cv, OfferGrid grid, CvTailorRequest request, bool withQuestions, CancellationToken cancellationToken)
    {
        var offer = AssistantJson.Data(new
        {
            request.Title,
            Demands = grid.Demands.Select((d, i) => new { Demand = i, d.Label, d.Wording, d.Kind }),
            grid.DiplomaLevel,
            grid.DiplomaField,
        });
        var output = await Ask(
            AiActions.OfferJudge, CvAssistantPrompts.Judge(withQuestions, request.Language, request.CvLanguage),
            [Data(NumberedCv.Of(cv)), Offer(offer)], JudgeFormat, Parse<JudgeOutput>, cancellationToken);
        return new OfferJudgement(
            (output.Verdicts ?? []).Select(v => new DemandVerdict(
                v.Demand, v.Verdict ?? "", v.Evidence ?? [], v.Question ?? "", v.Statement ?? "", v.HelpStatement ?? "")).ToList(),
            output.RelatedJobs ?? [], output.DiplomaLine ?? "", output.DiplomaLevel, output.DiplomaFits);
    }

    public async Task<CvReview> Review(CvDocument cv, CancellationToken cancellationToken)
    {
        var output = await Ask(
            AiActions.Review, CvAssistantPrompts.Review, [Data(NumberedCv.Of(cv))], ReviewFormat, Parse<ReviewOutput>, cancellationToken);
        return new CvReview(
            output.Title ?? "", output.Summary ?? "", (output.Weak ?? []).Select(w => new WeakLine(w.Line ?? "", w.Problem ?? "")).ToList(),
            output.Precise ?? [], output.Skills ?? "", output.Language ?? "");
    }

    public async Task<IReadOnlyList<OfferFitVerdict>> RankOffers(
        CvDocument cv, IReadOnlyList<OfferBrief> offers, string language, string countryCode, CancellationToken cancellationToken)
    {
        // Le début d'une annonce dit le métier, les missions et le niveau demandé ; la suite coûterait sans rien changer au rang.
        var list = AssistantJson.Data(offers.Select((offer, i) => new
        {
            Offer = i,
            offer.Title,
            offer.Company,
            offer.Location,
            offer.IsRemote,
            Text = offer.Text.Length <= RankedText ? offer.Text : offer.Text[..RankedText],
        }));
        var output = await Ask(
            AiActions.RankOffers, CvAssistantPrompts.RankOffers(language, countryCode), [Data(NumberedCv.Of(cv)), Offer(list)], RankFormat,
            Parse<RankOutput>, cancellationToken);
        return (output.Offers ?? []).Select(o => new OfferFitVerdict(o.Offer, o.Level ?? "", o.Reason ?? "", o.Evidence ?? [])).ToList();
    }

    public async Task<WrittenProfile> TailorProfile(CvDocument cv, CvTailorRequest request, CancellationToken cancellationToken)
    {
        // Un profil revenu dans une autre langue est redemandé une fois.
        return await RedoneOnce(
            read => AskIntact(
                AiActions.TailorProfile, request.Language, CvAssistantPrompts.TailorProfile(request.Language),
                [Data(NumberedCv.Of(cv)), Offer(request)], ProfileFormat, read, cancellationToken),
            answer =>
            {
                var output = Parse<WrittenProfile>(answer);
                return new WrittenProfile(output.Headline ?? "", output.Summary ?? "");
            },
            profile => CvLanguages.IsWrittenIn(request.Language, profile.Summary.Split(". ")));
    }

    public async Task<IReadOnlyList<WrittenLine>> TailorLines(CvDocument cv, string step, CvTailorRequest request, CancellationToken cancellationToken)
    {
        var (action, instructions) = step == TailoringSteps.Experiences
            ? (AiActions.TailorExperiences, CvAssistantPrompts.TailorExperiences(request.Language))
            : (AiActions.TailorSkills, CvAssistantPrompts.TailorSkills(request.Language));

        // Un CV à traduire revient parfois recopié dans sa langue, un chiffre se perd, ou « aider à » disparaît : on redemande une fois.
        return await RedoneOnce<IReadOnlyList<WrittenLine>>(
            read => AskIntact(
                action, request.Language, instructions, [Data(NumberedCv.Of(cv)), Offer(request)], TailoredLinesFormat, read,
                cancellationToken),
            answer => (Parse<TailoredLinesOutput>(answer).Lines ?? [])
                .Select(line => new WrittenLine(line.Kind ?? "", line.Text ?? "", line.From ?? [], line.Demand)).ToList(),
            lines => CvLanguages.IsWrittenIn(
                    request.Language,
                    lines.Where(line => line.Kind is CvLineKinds.Mission or CvLineKinds.Project or CvLineKinds.Volunteering).Select(line => line.Text))
                && !TailoringRules.LosesFacts(cv, lines));
    }

    public async Task<IReadOnlyList<WrittenCorrection>> CheckLines(
        IReadOnlyList<WrittenClaim> claims, string language, CancellationToken cancellationToken)
    {
        var output = await AskIntact(
            AiActions.TailorCheck, language, CvAssistantPrompts.CheckLines(language), [Data(AssistantJson.Data(claims))], CheckFormat,
            Parse<CheckOutput>, cancellationToken);
        return (output.Corrections ?? []).Select(c => new WrittenCorrection(c.Index, c.Text ?? "")).ToList();
    }

    public async Task<IReadOnlyList<TranslatedText>> Translate(
        IReadOnlyList<TranslatableText> texts, string language, CancellationToken cancellationToken)
    {
        var output = await AskIntact(
            AiActions.Translate, language, CvAssistantPrompts.Translate(language), [Data(AssistantJson.Data(texts))], TranslateFormat,
            Parse<TranslateOutput>, cancellationToken);
        return (output.Texts ?? []).Select(text => new TranslatedText(text.Index, text.Text ?? "")).ToList();
    }

    public async Task<string> Letter(CvDocument cv, CoverLetterRequest request, CancellationToken cancellationToken)
    {
        var offer = AssistantJson.Data(new { request.Title, request.Company, request.Missions, request.Skills });
        return await Ask(
            AiActions.Letter, CvAssistantPrompts.Letter(request.Tone, request.Language), [Cv(cv), Offer(offer)], format: null, Text,
            cancellationToken);
    }

    public async Task<WrittenOfferMessage> Message(
        CvDocument cv, CoverLetterRequest request, bool isEmail, CancellationToken cancellationToken)
    {
        var offer = AssistantJson.Data(new { request.Title, request.Company, request.Missions, request.Skills });
        var output = await AskIntact(
            AiActions.Message, request.Language, CvAssistantPrompts.Message(isEmail, request.Tone, request.Language),
            [Cv(cv), Offer(offer)], MessageFormat, Parse<WrittenOfferMessage>, cancellationToken);
        return new WrittenOfferMessage(output.Subject ?? "", output.Body ?? "");
    }

    public async Task<string> DescribeProject(ProjectNotes notes, string language, CancellationToken cancellationToken) =>
        await Ask(
            AiActions.DescribeProject, CvAssistantPrompts.Project(language), [Data(AssistantJson.Data(notes))], format: null, Text,
            cancellationToken, maxTokens: ProjectTokens);

    // Une description par élément d'origine ; un autre nombre rend une liste vide, que CvImprovementRules.Keep ignore.
    private static List<T> Describe<T>(IReadOnlyList<T> original, IReadOnlyList<string>? descriptions, Func<T, string, T> with) =>
        descriptions is not null && descriptions.Count == original.Count ? original.Select((item, i) => with(item, descriptions[i])).ToList() : [];

    /// <summary>Redemande une fois un texte revenu sans ses accents ; au-delà, la réponse est refusée.</summary>
    private async Task<T> AskIntact<T>(
        string action, string language, string instructions, IReadOnlyList<TextContent> contents, ChatResponseFormat format,
        Func<string, T> read, CancellationToken cancellationToken, int? maxTokens = null)
    {
        var source = string.Join('\n', contents.Select(content => content.Text));
        var isDamaged = false;
        try
        {
            return await Call(answer =>
            {
                var written = WrittenTexts(answer);
                if (LostCharacters.In(source, written) || (language == "fr" && LostCharacters.HasNoAccents(written)))
                {
                    isDamaged = true;
                    throw new AiOutputRejected();
                }

                return read(answer);
            });
        }
        catch (AiOutputRejected) when (isDamaged)
        {
            return await Call(answer => LostCharacters.In(source, WrittenTexts(answer)) ? throw new AiOutputRejected() : read(answer));
        }

        Task<T> Call(Func<string, T> checkedRead) =>
            Ask(action, instructions, [.. contents], format, checkedRead, cancellationToken, maxTokens: maxTokens);
    }

    /// <summary>
    /// Une réponse lue mais qui ne convient pas est rejetée, et rapportée comme telle, puis redemandée une fois ; la seconde est prise.
    /// </summary>
    private static async Task<T> RedoneOnce<T>(Func<Func<string, T>, Task<T>> write, Func<string, T> read, Func<T, bool> accept)
    {
        var isUnwanted = false;
        try
        {
            return await write(answer =>
            {
                var value = read(answer);
                if (accept(value))
                {
                    return value;
                }

                isUnwanted = true;
                throw new AiOutputRejected();
            });
        }
        catch (AiOutputRejected) when (isUnwanted)
        {
            return await write(read);
        }
    }

    /// <summary>Les textes écrits, sans les clés, les genres ni les repères : « éskill » dans un CV ne doit pas faire refuser <c>"kind":"skill"</c>.</summary>
    private static string WrittenTexts(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var texts = new List<string>();
            Collect(document.RootElement, texts);
            return string.Join('\n', texts);
        }
        catch (JsonException)
        {
            // Illisible : c'est la lecture du JSON qui la refuse.
            return "";
        }

        static void Collect(JsonElement element, List<string> texts)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.Object:
                    foreach (var property in element.EnumerateObject().Where(property => property.Name is not ("kind" or "from")))
                    {
                        Collect(property.Value, texts);
                    }

                    break;
                case JsonValueKind.Array:
                    foreach (var item in element.EnumerateArray())
                    {
                        Collect(item, texts);
                    }

                    break;
                case JsonValueKind.String:
                    texts.Add(element.GetString() ?? "");
                    break;
            }
        }
    }

    private static string Text(string answer) => answer;

    /// <summary>Un appel au modèle : sa réponse est lue, puis l'appel est rapporté avec son issue (UC-082).</summary>
    private async Task<T> Ask<T>(
        string action, string instructions, IList<AIContent> contents, ChatResponseFormat? format, Func<string, T> read,
        CancellationToken cancellationToken, Func<T, bool>? invents = null, int? maxTokens = null)
    {
        var version = await prompts.For(PromptFamily.CvAssistant, cancellationToken);
        ChatMessage[] messages = [new(ChatRole.System, version.Instructions(action, instructions)), new(ChatRole.User, contents)];
        // Température par défaut du modèle : Google déconseille de la baisser pour Gemini 3 (réponses dégradées).
        var options = new ChatOptions { ResponseFormat = format, MaxOutputTokens = maxTokens ?? MaxOutputTokens };
        ChatResponse response;
        try
        {
            response = await chat.GetResponseAsync(messages, options, cancellationToken);
        }
        catch (Exception error)
        {
            LogFailure(logger, action, error.GetType().Name);
            await Report(action, version, response: null, AiCallOutcomes.ProviderFailed);
            // Demande coupée par le candidat ou arrêt du serveur : le fournisseur a pu travailler, l'appel est inscrit quand même.
            if (error is OperationCanceledException && cancellationToken.IsCancellationRequested)
            {
                throw;
            }

            throw new AiUnavailable();
        }

        LogCall(logger, action, version.Name, response.Usage?.InputTokenCount, response.Usage?.OutputTokenCount);
        var outcome = AiCallOutcomes.OutputRejected;
        try
        {
            var value = read(response.Text);
            if (invents?.Invoke(value) == true)
            {
                outcome = AiCallOutcomes.FabricationRejected;
                throw new AiOutputRejected();
            }

            outcome = AiCallOutcomes.Succeeded;
            return value;
        }
        finally
        {
            await Report(action, version, response, outcome);
        }
    }

    private Task Report(string action, PromptVersion version, ChatResponse? response, string outcome) =>
        calls.Record(new AiCallResult(
            action, response?.ModelId ?? model, version.Name, outcome, response?.Usage?.InputTokenCount,
            response?.Usage?.OutputTokenCount));

    /// <summary>L'offre est une donnée non fiable : entre balises, sans pouvoir les fermer.</summary>
    private static TextContent Offer(CvTailorRequest request)
    {
        var offer = AssistantJson.Data(
            new { request.Title, request.Company, request.Missions, request.Skills, request.Education, request.Experience, request.Demands, request.Absent });
        return Offer(offer);
    }

    private static TextContent Offer(string json) => PromptData.Tagged("offre", json);

    /// <summary>Le CV sans ce qui ne sert pas à écrire : contacts, état civil, liens (UC-108) et référents ne partent pas chez le fournisseur d'IA.</summary>
    private static TextContent Cv(CvDocument cv) => Data(CvDocumentJson.Serialize(cv with
    {
        Identity = new CvIdentity(cv.Identity.FullName, cv.Identity.Headline, cv.Identity.City, "", ""),
        Referees = [],
        Links = [],
    }));

    private static TextContent Data(string text) => PromptData.Tagged("donnees", text);

    private static T Parse<T>(string text)
    {
        var json = text.Trim();
        if (json.StartsWith("```", StringComparison.Ordinal))
        {
            json = json[(json.IndexOf('\n', StringComparison.Ordinal) + 1)..].TrimEnd('`', ' ', '\n', '\r');
        }

        try
        {
            return JsonSerializer.Deserialize<T>(json, Json) ?? throw new AiOutputRejected();
        }
        catch (JsonException)
        {
            throw new AiOutputRejected();
        }
    }

    private static CvDocument Valid(CvDocument document)
    {
        try
        {
            return CvDocumentRules.Validate(document);
        }
        catch (CvDocumentInvalid)
        {
            throw new AiOutputRejected();
        }
    }

    private static ChatResponseFormatJson SchemaOf<T>(string name) =>
        ChatResponseFormat.ForJsonSchema(AIJsonUtilities.CreateJsonSchema(typeof(T), serializerOptions: Json), name);

    /// <summary>UC-108 : les liens ne se demandent pas à l'assistant ; ils se lisent dans le texte du fichier.</summary>
    private static ChatResponseFormatJson DocumentSchema() => ChatResponseFormat.ForJsonSchema(
        AIJsonUtilities.CreateJsonSchema(typeof(CvDocument), serializerOptions: Json, inferenceOptions: new AIJsonSchemaCreateOptions
        {
            TransformSchemaNode = (_, node) =>
            {
                (node as JsonObject)?["properties"]?.AsObject().Remove("links");
                return node;
            },
        }),
        "cv_document");

    private sealed record LinesOutput(IReadOnlyList<string> Lines);

    private sealed record ComposeOutput(string Summary, IReadOnlyList<ComposeExperience> Experiences);

    private sealed record ComposeExperience(IReadOnlyList<string> Missions);

    private sealed record JobChoicesOutput(IReadOnlyList<string>? Tasks, IReadOnlyList<string>? Skills, IReadOnlyList<string>? Degrees);

    private sealed record GridOutput(IReadOnlyList<GridDemandOutput>? Demands, int Years, int DiplomaLevel, string? DiplomaField);

    private sealed record GridDemandOutput(string? Label, string? Wording, string? Kind, bool Essential);

    private sealed record JudgeOutput(
        IReadOnlyList<VerdictOutput>? Verdicts, IReadOnlyList<string>? RelatedJobs, string? DiplomaLine, int DiplomaLevel, bool DiplomaFits);

    private sealed record VerdictOutput(
        int Demand, string? Verdict, IReadOnlyList<string>? Evidence, string? Question, string? Statement, string? HelpStatement);

    private sealed record ReviewOutput(
        string? Title, string? Summary, IReadOnlyList<WeakOutput>? Weak, IReadOnlyList<string>? Precise, string? Skills, string? Language);

    private sealed record WeakOutput(string? Line, string? Problem);

    private sealed record RankOutput(IReadOnlyList<RankedOutput>? Offers);

    private sealed record RankedOutput(int Offer, string? Level, string? Reason, IReadOnlyList<string>? Evidence);

    private sealed record TailoredLinesOutput(IReadOnlyList<LineOutput>? Lines);

    private sealed record LineOutput(string? Kind, string? Text, IReadOnlyList<string>? From, int? Demand);

    private sealed record CheckOutput(IReadOnlyList<CorrectionOutput>? Corrections);

    private sealed record CorrectionOutput(int Index, string? Text);

    private sealed record TranslateOutput(IReadOnlyList<TranslatedOutput>? Texts);

    private sealed record TranslatedOutput(int Index, string? Text);

    private sealed record ImproveOutput(IReadOnlyList<ImprovedSections> Variants);

    private sealed record ImprovedSections(
        string? Headline,
        string? Summary,
        IReadOnlyList<string>? Skills,
        IReadOnlyList<string>? Projects,
        IReadOnlyList<string>? Volunteering,
        IReadOnlyList<string>? Interests);

    [LoggerMessage(Level = LogLevel.Information, Message = "Assistant CV : {Action} ({PromptVersion}), {InputTokens} jetons lus, {OutputTokens} écrits")]
    private static partial void LogCall(ILogger logger, string action, string promptVersion, long? inputTokens, long? outputTokens);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Assistant CV : {Action} en échec ({ErrorType})")]
    private static partial void LogFailure(ILogger logger, string action, string errorType);
}