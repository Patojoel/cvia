using CvIa.Application.Cv.Ports;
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
internal sealed partial class GeminiPhotoRetoucher(Client client, string model, ILogger<GeminiPhotoRetoucher> logger) : IPhotoRetoucher
{
    public const string PromptVersion = "photo-retouch/v1";

    private const string Prompt =
        "Retouche cette photo d'identité pour un CV professionnel. Garde exactement le même visage, les mêmes traits, la même couleur de peau " +
        "et la même coiffure : ne change pas la personne. Mets un fond uni gris clair, une lumière douce et égale, une image nette, un cadrage " +
        "tête et épaules centré. Rends seulement l'image.";

    private const string AttirePrompt = " Habille la personne d'une tenue professionnelle sobre : veste sombre et chemise claire.";

    public async Task<byte[]> Retouch(CvImage photo, bool attire, CancellationToken cancellationToken)
    {
        GenerateContentResponse response;
        try
        {
            var content = new Content
            {
                Role = "user",
                Parts =
                [
                    new Part { Text = attire ? Prompt + AttirePrompt : Prompt },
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
        catch (Exception error) when (error is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            LogFailure(logger, PromptVersion, error.GetType().Name);
            throw new AiUnavailable();
        }

        var image = response.Candidates?
            .SelectMany(candidate => candidate.Content?.Parts ?? [])
            .Select(part => part.InlineData?.Data)
            .FirstOrDefault(data => data is { Length: > 0 });
        var tokens = response.UsageMetadata?.TotalTokenCount;
        LogCall(logger, PromptVersion, tokens, image is not null);
        return image ?? throw new AiOutputRejected();
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Retouche photo ({PromptVersion}) : {Tokens} jetons, image rendue : {HasImage}")]
    private static partial void LogCall(ILogger logger, string promptVersion, int? tokens, bool hasImage);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Retouche photo ({PromptVersion}) en échec ({ErrorType})")]
    private static partial void LogFailure(ILogger logger, string promptVersion, string errorType);
}