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

    public async Task<CvDocument> Tailor(CvDocument cv, CvTailorRequest request, CancellationToken cancellationToken)
    {
        var offer = JsonSerializer.Serialize(
            new { request.Title, request.Company, request.Missions, request.Skills, request.Education, request.Experience }, Json);
        var offerData = new TextContent($"<offre>\n{offer.Replace("</offre>", "", StringComparison.OrdinalIgnoreCase)}\n</offre>");
        var document = Parse<CvDocument>(await Ask(
            "tailor", CvAssistantPrompts.Tailor(request.Language), [Data(CvDocumentJson.Serialize(cv)), offerData], DocumentFormat,
            cancellationToken));
        return document with { Referees = document.Referees ?? [] };
    }

    public async Task<string> Letter(CvDocument cv, CoverLetterRequest request, CancellationToken cancellationToken)
    {
        var offer = JsonSerializer.Serialize(new { request.Title, request.Company, request.Missions, request.Skills }, Json);
        var offerData = new TextContent($"<offre>\n{offer.Replace("</offre>", "", StringComparison.OrdinalIgnoreCase)}\n</offre>");
        return await Ask(
            "letter", CvAssistantPrompts.Letter(request.Tone, request.Language), [Data(CvDocumentJson.Serialize(cv)), offerData], format: null,
            cancellationToken);
    }

    // Une description par élément d'origine ; un autre nombre rend une liste vide, que CvImprovementRules.Keep ignore.
    private static List<T> Describe<T>(IReadOnlyList<T> original, IReadOnlyList<string>? descriptions, Func<T, string, T> with) =>
        descriptions is not null && descriptions.Count == original.Count ? original.Select((item, i) => with(item, descriptions[i])).ToList() : [];

    private async Task<string> Ask(
        string action, string instructions, IList<AIContent> contents, ChatResponseFormat? format, CancellationToken cancellationToken)
    {
        ChatMessage[] messages = [new(ChatRole.System, instructions), new(ChatRole.User, contents)];
        var options = new ChatOptions { ResponseFormat = format, Temperature = 0.2f };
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

    private static TextContent Data(string text) => new($"<donnees>\n{text.Replace("</donnees>", "", StringComparison.OrdinalIgnoreCase)}\n</donnees>");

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