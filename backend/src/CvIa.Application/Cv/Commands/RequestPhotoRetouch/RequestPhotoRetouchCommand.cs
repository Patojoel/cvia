using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.RequestPhotoRetouch;

/// <summary>UC-046 : retoucher la photo du CV (3 crédits). <paramref name="Attire"/> : ajouter une tenue professionnelle.</summary>
public sealed record RequestPhotoRetouchCommand(Guid UserId, string IdempotencyKey, bool Attire) : ICommand<RequestPhotoRetouchResponse>;