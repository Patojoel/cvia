using CvIa.Application.Cv.Ports;
using CvIa.Domain.Cv;

namespace CvIa.Infrastructure.Cv.Assistant;

/// <summary>Développement et tests : rend la photo telle quelle, pour parcourir UC-046 sans fournisseur d'images.</summary>
internal sealed class ScriptedPhotoRetoucher : IPhotoRetoucher
{
    public Task<byte[]> Retouch(CvImage photo, bool attire, CancellationToken cancellationToken) => Task.FromResult(photo.Content);
}