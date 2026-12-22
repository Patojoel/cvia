using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.SavePhotoRetouch;

/// <summary>UC-046 : le résultat d'une tâche de retouche ; envoyée par le worker, jamais par une route.</summary>
public sealed record SavePhotoRetouchCommand(Guid UserId, Guid JobId, int PhotoVersion, byte[] Content) : ICommand<SavePhotoRetouchResponse>;