using CvIa.Application.Cv.Ports;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;

namespace CvIa.Infrastructure.Cv.Assistant;

/// <summary>Aucun fournisseur d'images : la retouche répond <c>AI_UNAVAILABLE</c> et les crédits réservés sont rendus.</summary>
internal sealed class UnavailablePhotoRetoucher : IPhotoRetoucher
{
    public Task<byte[]> Retouch(CvImage photo, bool attire, CancellationToken cancellationToken) => throw new AiUnavailable();
}