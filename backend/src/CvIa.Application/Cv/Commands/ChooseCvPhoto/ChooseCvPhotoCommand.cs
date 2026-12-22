using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.ChooseCvPhoto;

/// <summary>UC-046 R7 : utiliser la photo retouchée, ou revenir à l'originale. Gratuit.</summary>
public sealed record ChooseCvPhotoCommand(Guid UserId, bool Retouched) : ICommand<ChooseCvPhotoResponse>;