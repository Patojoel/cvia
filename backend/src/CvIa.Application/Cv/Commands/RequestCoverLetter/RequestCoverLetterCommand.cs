using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.RequestCoverLetter;

/// <summary>UC-062 : écrire (ou réécrire dans un autre ton) la lettre d'un CV adapté prêt, pour 2 crédits.</summary>
public sealed record RequestCoverLetterCommand(Guid UserId, Guid TailoredCvId, string Tone, string IdempotencyKey)
    : ICommand<RequestCoverLetterResponse>;