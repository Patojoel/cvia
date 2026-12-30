using CvIa.Application.Shared;

namespace CvIa.Application.Ai.Commands.CompleteAiJob;

/// <summary>
/// La tâche a réussi : envoyée, imbriquée, par la commande qui enregistre son résultat. <paramref name="Price"/> : le prix final s'il est
/// plus petit que les crédits réservés (UC-112 R2) ; le reste est rendu.
/// </summary>
public sealed record CompleteAiJobCommand(Guid UserId, Guid JobId, int? Price = null) : ICommand<CompleteAiJobResponse>;