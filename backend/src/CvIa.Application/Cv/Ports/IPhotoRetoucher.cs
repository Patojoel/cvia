using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Ports;

/// <summary>
/// UC-046 : retouche une photo de CV (fond uni, lumière, netteté, cadrage ; tenue professionnelle si <c>attire</c>), sans modifier le
/// visage. Rend l'image retouchée, vérifiée ensuite comme une photo envoyée. Indisponible : <see cref="Domain.Ai.Errors.AiUnavailable"/>.
/// </summary>
public interface IPhotoRetoucher
{
    Task<byte[]> Retouch(CvImage photo, bool attire, CancellationToken cancellationToken);
}