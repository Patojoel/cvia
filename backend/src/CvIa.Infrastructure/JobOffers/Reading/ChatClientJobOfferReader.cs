using System.Globalization;
using System.Text.Json;

using CvIa.Application.Ai.Ports;
using CvIa.Application.JobOffers.Ports;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobOffers.Errors;
using CvIa.Infrastructure.Ai;

using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace CvIa.Infrastructure.JobOffers.Reading;

/// <summary>
/// Le lecteur d'offres sur un vrai modèle (Gemini). Sortie JSON imposée par schéma ; la fiche est ensuite bornée par l'exécuteur (R7).
/// Une panne du fournisseur devient <see cref="AiUnavailable"/>, une réponse hors format <see cref="AiOutputRejected"/>.
/// </summary>
internal sealed partial class ChatClientJobOfferReader(
    IChatClient chat, string model, IAiCallLog calls, IActivePrompts prompts, ILogger<ChatClientJobOfferReader> logger) : IJobOfferReader
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static readonly ChatResponseFormatJson Format =
        ChatResponseFormat.ForJsonSchema(AIJsonUtilities.CreateJsonSchema(typeof(Output), serializerOptions: Json), "job_offer_sheet");

    public async Task<JobOfferSheet> Read(JobOfferContent content, CancellationToken cancellationToken)
    {
        AIContent data = content.Image is { } image
            ? new DataContent(image, content.ImageContentType ?? "image/jpeg")
            : PromptData.Tagged("donnees", content.Text ?? "");
        var output = await Ask([data], cancellationToken);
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

    private async Task<Output> Ask(IList<AIContent> contents, CancellationToken cancellationToken)
    {
        var version = await prompts.For(PromptFamily.JobOfferReader, cancellationToken);
        ChatMessage[] messages =
            [new(ChatRole.System, version.Instructions(AiActions.OfferRead, JobOfferReaderPrompts.Read)), new(ChatRole.User, contents)];
        ChatResponse response;
        try
        {
            response = await chat.GetResponseAsync(messages, new ChatOptions { ResponseFormat = Format }, cancellationToken);
        }
        catch (Exception error)
        {
            LogFailure(logger, error.GetType().Name);
            await Report(version, response: null, AiCallOutcomes.ProviderFailed);
            // Demande coupée par le candidat ou arrêt du serveur : le fournisseur a pu travailler, l'appel est inscrit quand même.
            if (error is OperationCanceledException && cancellationToken.IsCancellationRequested)
            {
                throw;
            }

            throw new AiUnavailable();
        }

        LogCall(logger, version.Name, response.Usage?.InputTokenCount, response.Usage?.OutputTokenCount);
        var outcome = AiCallOutcomes.OutputRejected;
        try
        {
            var output = Parse(response.Text);
            outcome = AiCallOutcomes.Succeeded;
            return output;
        }
        finally
        {
            await Report(version, response, outcome);
        }
    }

    private Task Report(PromptVersion version, ChatResponse? response, string outcome) =>
        calls.Record(new AiCallResult(
            AiActions.OfferRead, response?.ModelId ?? model, version.Name, outcome, response?.Usage?.InputTokenCount,
            response?.Usage?.OutputTokenCount));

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