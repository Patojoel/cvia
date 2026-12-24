using System.Globalization;
using System.Text.Json;

using CvIa.Application.JobOffers.Ports;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobOffers.Errors;

using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace CvIa.Infrastructure.JobOffers.Reading;

/// <summary>
/// Le lecteur d'offres sur un vrai modèle (Gemini). Sortie JSON imposée par schéma ; la fiche est ensuite bornée par l'exécuteur (R7).
/// Une panne du fournisseur devient <see cref="AiUnavailable"/>, une réponse hors format <see cref="AiOutputRejected"/>.
/// </summary>
internal sealed partial class ChatClientJobOfferReader(IChatClient chat, ILogger<ChatClientJobOfferReader> logger) : IJobOfferReader
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static readonly ChatResponseFormatJson Format =
        ChatResponseFormat.ForJsonSchema(AIJsonUtilities.CreateJsonSchema(typeof(Output), serializerOptions: Json), "job_offer_sheet");

    public async Task<JobOfferSheet> Read(JobOfferContent content, CancellationToken cancellationToken)
    {
        AIContent data = content.Image is { } image
            ? new DataContent(image, content.ImageContentType ?? "image/jpeg")
            : new TextContent($"<donnees>\n{(content.Text ?? "").Replace("</donnees>", "", StringComparison.OrdinalIgnoreCase)}\n</donnees>");
        var output = Parse(await Ask([data], cancellationToken));
        if (!output.IsJobOffer)
        {
            throw new NotAJobOffer();
        }

        return new JobOfferSheet(
            output.Title ?? "",
            output.Company ?? "",
            output.Location ?? "",
            output.ContractType ?? "",
            output.Missions ?? [],
            output.Skills ?? [],
            output.Education ?? "",
            output.Experience ?? "",
            output.Language is "en" ? "en" : "fr",
            DateOnly.TryParseExact(output.Deadline, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var deadline) ? deadline : null,
            new JobOfferContact(output.ContactEmail ?? "", output.ContactPhone ?? "", ""));
    }

    private async Task<string> Ask(IList<AIContent> contents, CancellationToken cancellationToken)
    {
        ChatMessage[] messages = [new(ChatRole.System, JobOfferReaderPrompts.Read), new(ChatRole.User, contents)];
        try
        {
            var response = await chat.GetResponseAsync(messages, new ChatOptions { ResponseFormat = Format, Temperature = 0.1f }, cancellationToken);
            LogCall(logger, JobOfferReaderPrompts.Version, response.Usage?.InputTokenCount, response.Usage?.OutputTokenCount);
            return response.Text;
        }
        catch (Exception error) when (error is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            LogFailure(logger, error.GetType().Name);
            throw new AiUnavailable();
        }
    }

    private static Output Parse(string text)
    {
        var json = text.Trim();
        if (json.StartsWith("```", StringComparison.Ordinal))
        {
            json = json[(json.IndexOf('\n', StringComparison.Ordinal) + 1)..].TrimEnd('`', ' ', '\n', '\r');
        }

        try
        {
            return JsonSerializer.Deserialize<Output>(json, Json) ?? throw new AiOutputRejected();
        }
        catch (JsonException)
        {
            throw new AiOutputRejected();
        }
    }

    private sealed record Output(
        bool IsJobOffer,
        string? Title,
        string? Company,
        string? Location,
        string? ContractType,
        IReadOnlyList<string>? Missions,
        IReadOnlyList<string>? Skills,
        string? Education,
        string? Experience,
        string? Language,
        string? Deadline,
        string? ContactEmail = null,
        string? ContactPhone = null);

    [LoggerMessage(Level = LogLevel.Information, Message = "Lecteur d'offres ({PromptVersion}) : {InputTokens} jetons lus, {OutputTokens} écrits")]
    private static partial void LogCall(ILogger logger, string promptVersion, long? inputTokens, long? outputTokens);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Lecteur d'offres en échec ({ErrorType})")]
    private static partial void LogFailure(ILogger logger, string errorType);
}