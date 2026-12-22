namespace CvIa.Infrastructure.Cv.Persistence;

/// <summary>UC-040 : la photo originale d'un compte, une par compte.</summary>
internal sealed class CvPhotoRecord
{
    public Guid UserId { get; set; }
    public byte[] Content { get; set; } = [];
    public string ContentType { get; set; } = "";
    public DateTimeOffset UploadedAt { get; set; }
    public int Version { get; set; }
}

/// <summary>UC-046 : la retouche de la photo, gardée à côté de l'originale ; <c>in_use</c> : le CV la montre.</summary>
internal sealed class CvPhotoRetouchRecord
{
    public Guid UserId { get; set; }
    public byte[] Content { get; set; } = [];
    public string ContentType { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public bool InUse { get; set; }
}