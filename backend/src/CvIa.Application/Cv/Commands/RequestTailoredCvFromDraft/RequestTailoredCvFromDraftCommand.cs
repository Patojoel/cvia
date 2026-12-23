using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.RequestTailoredCvFromDraft;

/// <summary>UC-063 : sans CV global, créer le CV global depuis les réponses ciblées, puis le CV adapté à l'offre, pour 4 crédits.</summary>
public sealed record RequestTailoredCvFromDraftCommand(Guid UserId, Guid TailoredCvId, Guid OfferId, string Language, string IdempotencyKey)
    : ICommand<RequestTailoredCvFromDraftResponse>;