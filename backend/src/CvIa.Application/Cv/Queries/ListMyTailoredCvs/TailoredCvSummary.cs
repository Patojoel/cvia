namespace CvIa.Application.Cv.Queries.ListMyTailoredCvs;

/// <summary>Une carte de Mes CV : titre « Poste · Entreprise », statut, score après, date ; l'offre sert à l'avertissement de UC-060 R10.</summary>
public sealed record TailoredCvSummary(
    Guid Id, Guid? OfferId, string Title, string Status, int? ScoreAfter, DateTimeOffset CreatedAt, string? Language, bool IsTranslation);