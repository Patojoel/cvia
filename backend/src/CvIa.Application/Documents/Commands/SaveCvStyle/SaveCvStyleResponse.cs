namespace CvIa.Application.Documents.Commands.SaveCvStyle;

/// <summary>L'apparence enregistrée, couleurs écrites en majuscules ; une couleur absente est celle du modèle.</summary>
public sealed record SaveCvStyleResponse(
    string Font, string TextSize, string Spacing, string PhotoShape, string? Accent, string? TextColor, string? Background);