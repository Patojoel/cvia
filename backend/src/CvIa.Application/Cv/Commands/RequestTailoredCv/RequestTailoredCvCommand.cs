using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.RequestTailoredCv;

/// <summary>
/// UC-060 : générer un CV adapté à une offre prête, pour 3 crédits. L'id vient du front ; <paramref name="Language"/> : fr ou en. Avec
/// <paramref name="LetterTone"/> (UC-062 R2), la lettre est écrite ensuite pour 1 crédit de plus.
/// </summary>
public sealed record RequestTailoredCvCommand(
    Guid UserId, Guid TailoredCvId, Guid OfferId, string Language, string IdempotencyKey, string? LetterTone = null)
    : ICommand<RequestTailoredCvResponse>;