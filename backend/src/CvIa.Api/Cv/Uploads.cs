using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

using Microsoft.AspNetCore.Http.Features;

namespace CvIa.Api.Cv;

/// <summary>
/// Lit un fichier d'un formulaire multipart, borné avant lecture : la limite globale de Kestrel (1 Mo) est relevée pour cette requête
/// seulement, et le corps s'arrête au-delà. Un fichier absent, vide ou trop gros devient le refus passé en paramètre.
/// </summary>
internal static class Uploads
{
    private const int FormOverhead = 64 * 1024;

    public static async Task<(byte[] Content, IFormCollection Form)> Read(
        HttpRequest request, string field, int maxBytes, Func<Exception> refusal, CancellationToken cancellationToken)
    {
        var limit = request.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (limit is { IsReadOnly: false })
        {
            limit.MaxRequestBodySize = maxBytes + FormOverhead;
        }

        if (!request.HasFormContentType || request.ContentLength > maxBytes + FormOverhead)
        {
            throw refusal();
        }

        IFormCollection form;
        try
        {
            form = await request.ReadFormAsync(cancellationToken);
        }
        catch (Exception error) when (error is BadHttpRequestException or InvalidDataException or IOException)
        {
            throw refusal();
        }

        var file = form.Files.GetFile(field);
        if (file is null || file.Length is 0 || file.Length > maxBytes)
        {
            throw refusal();
        }

        var content = new byte[file.Length];
        await using var stream = file.OpenReadStream();
        await stream.ReadExactlyAsync(content, cancellationToken);
        return (content, form);
    }

    public static Task<(byte[] Content, IFormCollection Form)> Document(HttpRequest request, CancellationToken cancellationToken) =>
        Read(request, "file", CvFiles.MaxDocumentBytes, () => new CvFileNotSupported(), cancellationToken);

    public static Task<(byte[] Content, IFormCollection Form)> Photo(HttpRequest request, CancellationToken cancellationToken) =>
        Read(request, "photo", CvFiles.MaxPhotoBytes, () => new PhotoNotSupported(), cancellationToken);

    public static Task<(byte[] Content, IFormCollection Form)> Audio(HttpRequest request, CancellationToken cancellationToken) =>
        Read(request, "audio", CvFiles.MaxAudioBytes, () => new AudioNotSupported(), cancellationToken);
}