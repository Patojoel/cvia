using System.Text.Json;

using CvIa.Application.Cv;
using CvIa.Application.Cv.Ports;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace CvIa.Infrastructure.Cv.Assistant;

/// <summary>
/// L'assistant sur un vrai modèle (<see cref="IChatClient"/> : Gemini aujourd'hui). Sortie JSON imposée par schéma puis relue
/// (<see cref="CvDocumentRules"/>, R7) ; contrôle anti-invention (<see cref="CvFacts"/>, R5). Une panne du fournisseur devient
/// <see cref="AiUnavailable"/>, une réponse hors format <see cref="AiOutputRejected"/>.
/// </summary>
internal sealed partial class ChatClientCvAssistant(IChatClient chat, ILogger<ChatClientCvAssistant> logger) : ICvAssistant
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static readonly ChatResponseFormatJson LinesFormat = SchemaOf<LinesOutput>("lines");
    private static readonly ChatResponseFormatJson DocumentFormat = SchemaOf<CvDocument>("cv_document");
    private static readonly ChatResponseFormatJson ComposeFormat = SchemaOf<ComposeOutput>("composed_cv");
    private static readonly ChatResponseFormatJson ImproveFormat = SchemaOf<ImproveOutput>("improved_sections");
    private static readonly ChatResponseFormatJson CompareFormat = SchemaOf<CompareOutput>("offer_demands");
    private static readonly ChatResponseFormatJson ProfileFormat = SchemaOf<WrittenProfile>("cv_profile");
    private static readonly ChatResponseFormatJson TailoredLinesFormat = SchemaOf<TailoredLinesOutput>("cv_lines");
    /// <summary>UC-093 : trois listes courtes ; un titre qui demanderait un long texte ne coûte pas plus.</summary>
    private const int JobChoicesTokens = 1500;

    private static readonly ChatResponseFormatJson JobChoicesFormat = SchemaOf<JobChoicesOutput>("job_choices");
    private static readonly ChatResponseFormatJson CheckFormat = SchemaOf<CheckOutput>("corrections");

    public async Task<IReadOnlyList<string>> Rewrite(string text, RewriteKind kind, string language, CancellationToken cancellationToken)
    {
        var output = Parse<LinesOutput>(await Ask(
            "rewrite", CvAssistantPrompts.Rewrite(kind == RewriteKind.Summary, language), [Data(text)], LinesFormat, cancellationToken));
        var lines = output.Lines.Select(line => line.Trim()).Where(line => line.Length > 0).ToList();
        return CvFacts.AddsNumbers(text, string.Join("\n", lines)) ? throw new AiOutputRejected() : lines;
    }

    public async Task<string> Transcribe(byte[] audio, string contentType, string language, CancellationToken cancellationToken) =>
        (await Ask("transcribe", CvAssistantPrompts.Transcribe(language), [new DataContent(audio, contentType)], null, cancellationToken)).Trim();

    public async Task<CvDocument> Read(CvSource source, CancellationToken cancellationToken)
    {
        AIContent content = source.Image is { } image
            ? new DataContent(image, source.ImageContentType ?? "image/jpeg")
            : Data(source.Text ?? "");
        var document = Valid(Parse<CvDocument>(await Ask("read", CvAssistantPrompts.Read, [content], DocumentFormat, cancellationToken)));
        return source.Text is { } text && CvFacts.InventsFacts(text, document) ? throw new AiOutputRejected() : document;
    }

    public async Task<CvDocument> Compose(CvDocument answers, CancellationToken cancellationToken)
    {
        var output = Parse<ComposeOutput>(await Ask(
            "compose", CvAssistantPrompts.Compose, [Data(CvDocumentJson.Serialize(answers))], ComposeFormat, cancellationToken));
        return Valid(CvFacts.KeepFacts(answers, output.Summary, output.Experiences.Select(e => e.Missions).ToList()));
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
        var output = Parse<ImproveOutput>(await Ask(
            "improve", CvAssistantPrompts.Improve(codes, request.Tone, request.Language), [Data(source), instruction], ImproveFormat, cancellationToken));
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
        var output = Parse<JobChoicesOutput>(await AskIntact(
            "job-choices", subject.Language, CvAssistantPrompts.SuggestForJob(subject.Language, subject.CountryCode), [Data(subject.Title)],
            JobChoicesFormat, cancellationToken, JobChoicesTokens));
        return new JobChoices(output.Tasks ?? [], output.Skills ?? [], output.Degrees ?? []);
    }

    public async Task<IReadOnlyList<OfferDemandProposal>> Compare(CvDocument cv, CvTailorRequest request, CancellationToken cancellationToken)
    {
        var output = Parse<CompareOutput>(await Ask(
            "compare", CvAssistantPrompts.Compare(request.Language, request.CvLanguage), [Data(NumberedCv.Of(cv)), Offer(request)], CompareFormat, cancellationToken));
        return (output.Demands ?? [])
            .Select(d => new OfferDemandProposal(d.Label ?? "", d.Evidence ?? [], d.Question ?? "", d.Statement ?? "", d.HelpStatement ?? ""))
            .ToList();
    }

    public async Task<WrittenProfile> TailorProfile(CvDocument cv, CvTailorRequest request, CancellationToken cancellationToken)
    {
        var profile = await Write();
        return CvLanguages.IsWrittenIn(request.Language, profile.Summary.Split(". ")) ? profile : await Write();

        async Task<WrittenProfile> Write()
        {
            var output = Parse<WrittenProfile>(await AskIntact(
                "tailor-profile", request.Language, CvAssistantPrompts.TailorProfile(request.Language), [Data(NumberedCv.Of(cv)), Offer(request)],
                ProfileFormat, cancellationToken));
            return new WrittenProfile(output.Headline ?? "", output.Summary ?? "");
        }
    }

    public async Task<IReadOnlyList<WrittenLine>> TailorLines(CvDocument cv, string step, CvTailorRequest request, CancellationToken cancellationToken)
    {
        var instructions = step == TailoringSteps.Experiences
            ? CvAssistantPrompts.TailorExperiences(request.Language)
            : CvAssistantPrompts.TailorSkills(request.Language);
        var lines = await Write();
        // Un CV à traduire revient parfois recopié dans sa langue, un chiffre se perd, ou « aider à » disparaît : on redemande une fois.
        return InRequestedLanguage() && !TailoringRules.LosesFacts(cv, lines) ? lines : await Write();

        async Task<IReadOnlyList<WrittenLine>> Write()
        {
            var output = Parse<TailoredLinesOutput>(await AskIntact(
                $"tailor-{step}", request.Language, instructions, [Data(NumberedCv.Of(cv)), Offer(request)], TailoredLinesFormat, cancellationToken));
            return (output.Lines ?? []).Select(line => new WrittenLine(line.Kind ?? "", line.Text ?? "", line.From ?? [], line.Demand)).ToList();
        }

        bool InRequestedLanguage() => CvLanguages.IsWrittenIn(
            request.Language,
            lines.Where(line => line.Kind is CvLineKinds.Mission or CvLineKinds.Project or CvLineKinds.Volunteering).Select(line => line.Text));
    }

    public async Task<IReadOnlyList<WrittenCorrection>> CheckLines(
        IReadOnlyList<WrittenClaim> claims, string language, CancellationToken cancellationToken)
    {
        var output = Parse<CheckOutput>(await AskIntact(
            "tailor-check", language, CvAssistantPrompts.CheckLines(language), [Data(AssistantJson.Data(claims))], CheckFormat, cancellationToken));
        return (output.Corrections ?? []).Select(c => new WrittenCorrection(c.Index, c.Text ?? "")).ToList();
    }

    public async Task<string> Letter(CvDocument cv, CoverLetterRequest request, CancellationToken cancellationToken)
    {
        var offer = AssistantJson.Data(new { request.Title, request.Company, request.Missions, request.Skills });
        var offerData = new TextContent($"<offre>\n{offer.Replace("</offre>", "", StringComparison.OrdinalIgnoreCase)}\n</offre>");
        return await Ask(
            "letter", CvAssistantPrompts.Letter(request.Tone, request.Language), [Data(CvDocumentJson.Serialize(cv)), offerData], format: null,
            cancellationToken);
    }

    // Une description par élément d'origine ; un autre nombre rend une liste vide, que CvImprovementRules.Keep ignore.
    private static List<T> Describe<T>(IReadOnlyList<T> original, IReadOnlyList<string>? descriptions, Func<T, string, T> with) =>
        descriptions is not null && descriptions.Count == original.Count ? original.Select((item, i) => with(item, descriptions[i])).ToList() : [];

    /// <summary>Redemande une fois un texte revenu sans ses accents ; au-delà, la réponse est refusée.</summary>
    private async Task<string> AskIntact(
        string action, string language, string instructions, IReadOnlyList<TextContent> contents, ChatResponseFormat format, CancellationToken cancellationToken,
        int? maxTokens = null)
    {
        var source = string.Join('\n', contents.Select(content => content.Text));
        var text = await Ask(action, instructions, [.. contents], format, cancellationToken, maxTokens);
        var written = WrittenTexts(text);
        if (LostCharacters.In(source, written) || (language == "fr" && LostCharacters.HasNoAccents(written)))
        {
            text = await Ask(action, instructions, [.. contents], format, cancellationToken, maxTokens);
            written = WrittenTexts(text);
        }

        return LostCharacters.In(source, written) ? throw new AiOutputRejected() : text;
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

    private async Task<string> Ask(
        string action, string instructions, IList<AIContent> contents, ChatResponseFormat? format, CancellationToken cancellationToken, int? maxTokens = null)
    {
        ChatMessage[] messages = [new(ChatRole.System, instructions), new(ChatRole.User, contents)];
        // Température par défaut du modèle : Google déconseille de la baisser pour Gemini 3 (réponses dégradées).
        var options = new ChatOptions { ResponseFormat = format, MaxOutputTokens = maxTokens };
        try
        {
            var response = await chat.GetResponseAsync(messages, options, cancellationToken);
            LogCall(logger, action, CvAssistantPrompts.Version, response.Usage?.InputTokenCount, response.Usage?.OutputTokenCount);
            return response.Text;
        }
        catch (Exception error) when (error is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            LogFailure(logger, action, error.GetType().Name);
            throw new AiUnavailable();
        }
    }

    /// <summary>L'offre est une donnée non fiable : entre balises, sans pouvoir les fermer.</summary>
    private static TextContent Offer(CvTailorRequest request)
    {
        var offer = AssistantJson.Data(
            new { request.Title, request.Company, request.Missions, request.Skills, request.Education, request.Experience, request.Demands, request.Absent });
        return new TextContent($"<offre>\n{offer.Replace("</offre>", "", StringComparison.OrdinalIgnoreCase)}\n</offre>");
    }

    private static TextContent Data(string text)
    {
        // Une seule passe laisserait « </don</donnees>nees> » reformer la balise.
        while (text.Contains("</donnees>", StringComparison.OrdinalIgnoreCase))
        {
            text = text.Replace("</donnees>", "", StringComparison.OrdinalIgnoreCase);
        }

        return new TextContent($"<donnees>\n{text}\n</donnees>");
    }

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

    private sealed record LinesOutput(IReadOnlyList<string> Lines);

    private sealed record ComposeOutput(string Summary, IReadOnlyList<ComposeExperience> Experiences);

    private sealed record ComposeExperience(IReadOnlyList<string> Missions);

    private sealed record JobChoicesOutput(IReadOnlyList<string>? Tasks, IReadOnlyList<string>? Skills, IReadOnlyList<string>? Degrees);

    private sealed record CompareOutput(IReadOnlyList<DemandOutput>? Demands);

    private sealed record DemandOutput(string? Label, IReadOnlyList<string>? Evidence, string? Question, string? Statement, string? HelpStatement);

    private sealed record TailoredLinesOutput(IReadOnlyList<LineOutput>? Lines);

    private sealed record LineOutput(string? Kind, string? Text, IReadOnlyList<string>? From, int? Demand);

    private sealed record CheckOutput(IReadOnlyList<CorrectionOutput>? Corrections);

    private sealed record CorrectionOutput(int Index, string? Text);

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