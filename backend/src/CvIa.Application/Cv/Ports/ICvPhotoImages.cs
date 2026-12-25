namespace CvIa.Application.Cv.Ports;

public interface ICvPhotoImages
{
    /// <summary>
    /// Refait la photo (JPEG, PNG ou WebP, 2 Mo au plus) en JPEG de 1 200 px au plus, sans aucune donnée cachée (lieu, appareil) : elle part
    /// dans des fichiers envoyés à des employeurs. Autre chose : <c>PhotoNotSupported</c>.
    /// </summary>
    Task<byte[]> ToJpeg(byte[] content, CancellationToken cancellationToken);
}