namespace CvIa.Application.Portfolios.Ports;

public interface IPortfolioImages
{
    /// <summary>
    /// Refait l'image (JPEG, PNG ou WebP, 2 Mo au plus) en WebP de 1 600 px au plus, sans aucune donnée cachée.
    /// Autre chose : <c>PortfolioImageInvalid</c>.
    /// </summary>
    Task<byte[]> ToWebP(byte[] content, CancellationToken cancellationToken);
}