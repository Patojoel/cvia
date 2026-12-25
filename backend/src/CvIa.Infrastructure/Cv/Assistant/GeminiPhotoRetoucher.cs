using CvIa.Application.Ai.Ports;
using CvIa.Application.Cv.Ports;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;

using Google.GenAI;
using Google.GenAI.Types;

using Microsoft.Extensions.Logging;

namespace CvIa.Infrastructure.Cv.Assistant;

/// <summary>
/// UC-046 : retouche par un modèle d'image Gemini (<c>Ai:Gemini:ImageModel</c>). L'offre gratuite n'en donne pas l'accès : sans
/// facturation Google, l'appel est refusé, la tâche échoue et les crédits sont rendus. Aucun texte du candidat n'entre dans la consigne.
/// </summary>
internal sealed partial class GeminiPhotoRetoucher(
    Client client, string model, IAiCallLog calls, IActivePrompts prompts, ILogger<GeminiPhotoRetoucher> logger) : IPhotoRetoucher
{
    public const string Version = "photo-retouch/v1";

    private const string Prompt =
        "Retouche cette photo d'identité pour un CV professionnel. Garde exactement le même visage, les mêmes traits, la même couleur de peau " +
        "et la même coiffure : ne change pas la personne. Mets un fond uni gris clair, une lumière douce et égale, une image nette, un cadrage " +
        "tête et épaules centré. Rends seulement l'image.";

    private const string AttirePrompt = " Habille la personne d'une tenue professionnelle sobre : veste sombre et chemise claire.";

    public async Task<byte[]> Retouch(CvImage photo, bool attire, CancellationToken cancellationToken)
    {
        var version = await prompts.For(PromptFamily.PhotoRetouch, cancellationToken);
        var instructions = version.Instructions(AiActions.PhotoRetouch, attire ? Prompt + AttirePrompt : Prompt);
        GenerateContentResponse response;
        try
        {
            var content = new Content
            {
                Role = "user",
                Parts =
                [
                    new Part { Text = instructions },
                    new Part { InlineData = new Blob { Data = photo.Content, MimeType = photo.ContentType } },
                ],
            };
            // Carré de 1024 px : assez net pour un CV, et sous la limite de 2 Mo d'une photo (au-delà : refusée, crédits rendus).
            var config = new GenerateContentConfig
            {
                ResponseModalities = ["IMAGE"],
                ImageConfig = new ImageConfig { AspectRatio = "1:1", ImageSize = "1K" },
            };
            response = await client.Models.GenerateContentAsync(model, [content], config, cancellationToken);
        }
        catch (Exception error)
        {
            LogFailure(logger, version.Name, error.GetType().Name);
            await Report(version, usage: null, AiCallOutcomes.ProviderFailed);
            // Demande coupée par le candidat ou arrêt du serveur : le fournisseur a pu travailler, l'appel est inscrit quand même.
            if (error is OperationCanceledException && cancellationToken.IsCancellationRequested)
            {
                throw;
            }

            throw new AiUnavailable();
        }

        var image = response.Candidates?
            .SelectMany(candidate => candidate.Content?.Parts ?? [])
            .Select(part => part.InlineData?.Data)
            .FirstOrDefault(data => data is { Length: > 0 });
        var tokens = response.UsageMetadata?.TotalTokenCount;
        LogCall(logger, version.Name, tokens, image is not null);
        await Report(version, response.UsageMetadata, image is null ? AiCallOutcomes.OutputRejected : AiCallOutcomes.Succeeded);
        return image ?? throw new AiOutputRejected();
    }

    // La réflexion du modèle est facturée comme ce qu'il écrit.
    private Task Report(PromptVersion version, GenerateContentResponseUsageMetadata? usage, string outcome) =>
        calls.Record(new AiCallResult(
            AiActions.PhotoRetouch, model, version.Name, outcome, usage?.PromptTokenCount,
            usage?.CandidatesTokenCount + (usage?.ThoughtsTokenCount ?? 0)));

    [LoggerMessage(Level = LogLevel.Information, Message = "Retouche photo ({PromptVersion}) : {Tokens} jetons, image rendue : {HasImage}")]
    private static partial void LogCall(ILogger logger, string promptVersion, int? tokens, bool hasImage);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Retouche photo ({PromptVersion}) en échec ({ErrorType})")]
    private static partial void LogFailure(ILogger logger, string promptVersion, string errorType);
}