using CvIa.Application.Shared;
using CvIa.Domain.Ai;

namespace CvIa.Application.Ai.Commands.RequestAiJob;

/// <summary>
/// Demande une tâche IA payante : réserve <paramref name="Credits"/> crédits et enregistre la tâche avec son entrée, dans une transaction.
/// Envoyée par la commande d'un cas d'usage (ex. importer un CV), jamais par une route.
/// </summary>
public sealed record RequestAiJobCommand(Guid UserId, string Kind, int Credits, string IdempotencyKey, AiJobInput Input) : ICommand<RequestAiJobResponse>;