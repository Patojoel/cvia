using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.CompleteCvDraft;

/// <summary>UC-031 : « Créer mon CV » ; 3 crédits réservés au clic (R4).</summary>
public sealed record CompleteCvDraftCommand(Guid UserId, string IdempotencyKey) : ICommand<CompleteCvDraftResponse>;