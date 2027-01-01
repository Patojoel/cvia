using System.Globalization;
using System.Text.Json;

using CvIa.Application.Ai.Ports;
using CvIa.Application.JobCatalog.Ports;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.JobCatalog;
using CvIa.Infrastructure.Ai;

using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace CvIa.Infrastructure.JobCatalog.Reading;

/// <summary>Le lecteur d'annonces sur un vrai modèle (Gemini) : schéma fermé, des champs seulement, jamais une action.</summary>
internal sealed partial class ChatClientPostingAssistant(
    IChatClient chat, string model, IAiCallLog calls, IActivePrompts prompts, ILogger<ChatClientPostingAssistant> logger) : IPostingAssistant
{
    // Des champs et deux listes courtes : au-delà, la page fait parler le modèle, et chaque jeton se paie.
    private const int MaxOutputTokens = 2_000;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static readonly ChatResponseFormatJson Format =
        ChatResponseFormat.ForJsonSchema(AIJsonUtilities.CreateJsonSchema(typeof(Output), serializerOptions: Json), "catalog_posting");

    private static readonly ChatResponseFormatJson ClassifyFormat =
        ChatResponseFormat.ForJsonSchema(AIJsonUtilities.CreateJsonSchema(typeof(Answers), serializerOptions: Json), "posting_trades");

    public async Task<PostingAnswer> Read(string pageText, CancellationToken cancellationToken)
    {
        var version = await prompts.For(PromptFamily.PostingReader, cancellationToken);
        ChatMessage[] messages =
        [
            new(ChatRole.System, version.Instructions(AiActions.PostingRead, PostingAssistantPrompts.Read)),
            new(ChatRole.User, [PromptData.Tagged("donnees", pageText)]),
        ];
        return await Send(version, AiActions.PostingRead, messages, Format, Parse, cancellationToken);
    }

    public async Task<IReadOnlyList<IReadOnlyList<string>>> Classify(
        IReadOnlyList<string> titles, IReadOnlyList<Trade> trades, CancellationToken cancellationToken)
    {
        var version = await prompts.For(PromptFamily.PostingReader, cancellationToken);
        var list = string.Join('\n', trades.Select(trade => $"{trade.Code} : {trade.NameFr}"));
        var numbered = string.Join('\n', titles.Select((title, index) => string.Create(CultureInfo.InvariantCulture, $"{index + 1}. {title}")));
        ChatMessage[] messages =
        [
            new(ChatRole.System, version.Instructions(AiActions.TradeClassify, PostingAssistantPrompts.Classify)),
            new(ChatRole.User, [PromptData.Tagged("donnees", list), PromptData.Tagged("donnees", numbered)]),
        ];
        return await Send(version, AiActions.TradeClassify, messages, ClassifyFormat, text => ParseCodes(text, titles.Count), cancellationToken);
    }

    private async Task<T> Send<T>(
        PromptVersion version, string action, ChatMessage[] messages, ChatResponseFormatJson format, Func<string, T> parse,
        CancellationToken cancellationToken)
    {
        ChatResponse response;
        try
        {
            response = await chat.GetResponseAsync(messages, new ChatOptions { ResponseFormat = format, MaxOutputTokens = MaxOutputTokens }, cancellationToken);
        }
        catch (Exception error)
        {
            LogFailure(logger, error.GetType().Name);
            await Report(version, action, usage: null, AiCallOutcomes.ProviderFailed);
            if (error is OperationCanceledException && cancellationToken.IsCancellationRequested)
            {
                throw;
            }

            throw new AiUnavailable();
        }

        var outcome = AiCallOutcomes.OutputRejected;
        try
        {
            var answer = parse(response.Text);
            outcome = AiCallOutcomes.Succeeded;
            return answer;
        }
        finally
        {
            await Report(version, action, response.Usage, outcome);
        }
    }

    private Task Report(PromptVersion version, string action, UsageDetails? usage, string outcome) =>
        calls.Record(new AiCallResult(action, model, version.Name, outcome, usage?.InputTokenCount, AiUsage.OutputTokens(usage)));

    private static T Deserialize<T>(string text)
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

    // Seuls les codes sont pris, par le numéro du titre ; la liste fermée est vérifiée ensuite.
    private static IReadOnlyList<string>[] ParseCodes(string text, int count)
    {
        var codes = new IReadOnlyList<string>[count];
        Array.Fill(codes, []);
        foreach (var answer in Deserialize<Answers>(text).Titles ?? throw new AiOutputRejected())
        {
            if (answer.Number >= 1 && answer.Number <= count)
            {
                codes[answer.Number - 1] = answer.Codes ?? [];
            }
        }

        return codes;
    }

    private static PostingAnswer Parse(string text)
    {
        var output = Deserialize<Output>(text);
        return new PostingAnswer(
            output.IsJobOffer,
            // Ni « non » ni vide : le doute refuse.
            output.AsksMoney is not (null or "" or "no"),
            new PostingDraft(
                output.Title, output.Company, output.Location, output.ContractType, output.Salary, output.PostedText, output.DeadlineText,
                output.IsRemote, output.ResidentsOnly, output.Missions, output.Skills, output.ContactEmail, output.ContactPhone,
                output.Language is "en" ? "en" : "fr"));
    }

    private sealed record Answers(IReadOnlyList<Answer>? Titles);

    private sealed record Answer(int Number, IReadOnlyList<string>? Codes);

    private sealed record Output(
        bool IsJobOffer,
        string? Title,
        string? Company,
        string? Location,
        string? ContractType,
        string? Salary,
        string? PostedText,
        string? DeadlineText,
        bool IsRemote,
        bool ResidentsOnly,
        IReadOnlyList<string>? Missions,
        IReadOnlyList<string>? Skills,
        string? ContactEmail,
        string? ContactPhone,
        string? AsksMoney,
        string? Language);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Lecteur d'annonces en échec ({ErrorType})")]
    private static partial void LogFailure(ILogger logger, string errorType);
}