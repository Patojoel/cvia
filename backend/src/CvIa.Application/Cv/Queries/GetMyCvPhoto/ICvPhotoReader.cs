namespace CvIa.Application.Cv.Queries.GetMyCvPhoto;

public enum CvPhotoVariant
{
    Current,
    Original,
    Retouched,
}

/// <summary>Une image de la photo du compte.</summary>
public sealed record CvPhotoImage(byte[] Content, string ContentType);

public interface ICvPhotoReader
{
    Task<CvPhotoReadModel?> Find(Guid userId, CancellationToken cancellationToken);

    Task<CvPhotoImage?> Image(Guid userId, CvPhotoVariant variant, CancellationToken cancellationToken);
}