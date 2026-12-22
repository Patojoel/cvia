namespace CvIa.Application.Cv.Commands.UploadCvPhoto;

/// <summary>La photo enregistrée.</summary>
/// <param name="ContentType">Type lu sur le contenu.</param>
/// <param name="IsReplaced">Vrai si elle remplace une photo (et efface sa retouche).</param>
public sealed record UploadCvPhotoResponse(string ContentType, bool IsReplaced);