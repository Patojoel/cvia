using CvIa.Application.Shared;
using CvIa.Domain.Ai;

namespace CvIa.Application.Ai.Commands.RecordAiCall;

/// <summary>UC-082 : inscrire le coût d'un appel au modèle.</summary>
public sealed record RecordAiCallCommand(Guid? UserId, Guid? JobId, AiCallResult Call, string? CountryCode = null) : ICommand<RecordAiCallResponse>;