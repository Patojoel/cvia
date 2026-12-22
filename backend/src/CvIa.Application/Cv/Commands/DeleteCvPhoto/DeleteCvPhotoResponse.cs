namespace CvIa.Application.Cv.Commands.DeleteCvPhoto;

/// <summary>Faux si le compte n'avait pas de photo : retirer deux fois ne refuse rien.</summary>
public sealed record DeleteCvPhotoResponse(bool IsDeleted);