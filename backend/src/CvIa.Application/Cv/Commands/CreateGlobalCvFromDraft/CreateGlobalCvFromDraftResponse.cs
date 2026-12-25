namespace CvIa.Application.Cv.Commands.CreateGlobalCvFromDraft;

/// <summary>Le CV global créé ; <c>null</c> si la tâche avait déjà échoué (crédits rendus) : rien n'est créé.</summary>
public sealed record CreateGlobalCvFromDraftResponse(Guid? GlobalCvId);