using CvIa.Domain.Cv.Errors;
using CvIa.Domain.Shared;

namespace CvIa.Domain.Cv;

/// <summary>Une image et son type, vérifié sur le contenu (<see cref="CvFiles.PhotoType"/>).</summary>
public sealed record CvImage(byte[] Content, string ContentType)
{
    public static CvImage Of(byte[] content) => new(content, CvFiles.PhotoType(content));
}

/// <summary>UC-046 : une retouche et l'heure où elle a été livrée.</summary>
public sealed record CvRetouch(CvImage Image, DateTimeOffset CreatedAt);

/// <summary>
/// La photo du CV, une par compte (son id est celui du compte). UC-040 : envoyée, remplacée ou retirée. UC-046 : une retouche s'ajoute
/// à l'originale sans la remplacer ; le candidat choisit laquelle utiliser (R7). Une nouvelle photo efface la retouche (R1).
/// </summary>
public sealed class CvPhoto : AggregateRoot
{
    private CvPhoto(Guid userId, CvImage original, DateTimeOffset uploadedAt)
        : base(userId)
    {
        Original = original;
        UploadedAt = uploadedAt;
    }

    private CvPhoto(Guid userId, CvImage original, DateTimeOffset uploadedAt, CvRetouch? retouch, bool usesRetouched, int version)
        : base(userId, version)
    {
        Original = original;
        UploadedAt = uploadedAt;
        Retouch = retouch;
        UsesRetouched = usesRetouched && retouch is not null;
    }

    public Guid UserId => Id;

    public CvImage Original { get; private set; }

    public DateTimeOffset UploadedAt { get; private set; }

    public CvRetouch? Retouch { get; private set; }

    public CvImage? Retouched => Retouch?.Image;

    public bool UsesRetouched { get; private set; }

    /// <summary>L'image que montrent le CV et ses fichiers.</summary>
    public CvImage Current => UsesRetouched && Retouched is { } retouched ? retouched : Original;

    public static CvPhoto Upload(Guid userId, byte[] content, DateTimeOffset now) => new(userId, CvImage.Of(content), now);

    public static CvPhoto Restore(Guid userId, CvImage original, DateTimeOffset uploadedAt, CvRetouch? retouch, bool usesRetouched, int version) =>
        new(userId, original, uploadedAt, retouch, usesRetouched, version);

    /// <summary>UC-040 : une nouvelle photo remplace l'ancienne et efface sa retouche (R1).</summary>
    public void Replace(byte[] content, DateTimeOffset now)
    {
        Original = CvImage.Of(content);
        UploadedAt = now;
        Retouch = null;
        UsesRetouched = false;
    }

    /// <summary>
    /// UC-046 : la retouche de la photo dans sa version <paramref name="photoVersion"/>. Remplacée entre-temps : <see cref="CvPhotoChanged"/>
    /// (R8). La retouche n'est pas utilisée tant que le candidat ne l'a pas choisie.
    /// </summary>
    public void ReceiveRetouch(int photoVersion, byte[] content, DateTimeOffset now)
    {
        if (photoVersion != Version)
        {
            throw new CvPhotoChanged();
        }

        Retouch = new CvRetouch(CvImage.Of(content), now);
        UsesRetouched = false;
    }

    /// <summary>UC-046 R7 : utiliser la retouche, ou revenir à l'originale. Sans retouche : <see cref="CvPhotoRetouchMissing"/>.</summary>
    public void Use(bool retouched)
    {
        if (retouched && Retouch is null)
        {
            throw new CvPhotoRetouchMissing();
        }

        UsesRetouched = retouched;
    }
}