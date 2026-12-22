using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.DeleteCvPhoto;

/// <summary>UC-040 : retire la photo et sa retouche.</summary>
public sealed record DeleteCvPhotoCommand(Guid UserId) : ICommand<DeleteCvPhotoResponse>;