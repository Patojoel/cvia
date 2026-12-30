using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.UploadCvPhoto;

/// <summary>
/// UC-040 : envoie la photo du CV, déjà recadrée et réduite par le téléphone (R1). En étapes : la photo est refaite sans connexion à la base
/// ouverte.
/// </summary>
public sealed record UploadCvPhotoCommand(Guid UserId, byte[] Content) : ICommand<UploadCvPhotoResponse>, ICommandInSteps;