namespace CvIa.Application.Documents.Queries.GetMyCvStyle;

/// <summary>UC-048 : l'apparence mémorisée, ou celle des modèles si le candidat n'a rien choisi.</summary>
/// <param name="Font">lato, inter, merriweather ou source-sans.</param>
/// <param name="TextSize">small, normal ou large.</param>
/// <param name="Spacing">tight, normal ou airy.</param>
/// <param name="PhotoShape">square ou round.</param>
/// <param name="Accent">Couleur principale (#RRGGBB), ou <c>null</c> pour celle du modèle.</param>
/// <param name="TextColor">Couleur du texte, ou <c>null</c> (noir).</param>
/// <param name="Background">Couleur du fond de la page, ou <c>null</c> (blanc).</param>
/// <param name="IsSaved">Vrai si le candidat a déjà enregistré une apparence.</param>
public sealed record CvStyleReadModel(
    string Font, string TextSize, string Spacing, string PhotoShape, string? Accent, string? TextColor, string? Background, bool IsSaved);