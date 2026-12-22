using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.RequestCvImprovement;

/// <summary>
/// UC-047 : faire améliorer des sections du CV global par l'IA (1 crédit pour une section, 2 pour plusieurs). <paramref name="Tone"/> :
/// none, shorter, formal ou impactful ; <paramref name="Instruction"/> : consigne facultative du candidat (200 caractères).
/// </summary>
public sealed record RequestCvImprovementCommand(
    Guid UserId, string IdempotencyKey, IReadOnlyList<string> Sections, string Tone, string Instruction, string Language)
    : ICommand<RequestCvImprovementResponse>;