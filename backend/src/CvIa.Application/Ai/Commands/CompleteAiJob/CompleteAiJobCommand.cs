using CvIa.Application.Shared;

namespace CvIa.Application.Ai.Commands.CompleteAiJob;

/// <summary>La tâche a réussi : envoyée, imbriquée, par la commande qui enregistre son résultat.</summary>
public sealed record CompleteAiJobCommand(Guid UserId, Guid JobId) : ICommand<CompleteAiJobResponse>;