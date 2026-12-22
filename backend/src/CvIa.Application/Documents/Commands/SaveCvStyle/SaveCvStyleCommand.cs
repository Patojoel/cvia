using CvIa.Application.Shared;

namespace CvIa.Application.Documents.Commands.SaveCvStyle;

/// <summary>UC-048 : mémorise l'apparence du CV (couleurs, police, taille, espacement, forme de la photo). Gratuit.</summary>
public sealed record SaveCvStyleCommand(
    Guid UserId, string Font, string TextSize, string Spacing, string PhotoShape, string? Accent, string? TextColor, string? Background)
    : ICommand<SaveCvStyleResponse>;