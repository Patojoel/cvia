using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.SaveCvPhoto;

/// <summary>UC-040 : enregistrer la photo du CV, déjà refaite par le serveur.</summary>
public sealed record SaveCvPhotoCommand(Guid UserId, byte[] Content) : ICommand<SaveCvPhotoResponse>;