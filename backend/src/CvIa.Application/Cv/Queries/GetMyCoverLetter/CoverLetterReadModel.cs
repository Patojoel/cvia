namespace CvIa.Application.Cv.Queries.GetMyCoverLetter;

/// <summary>
/// La lettre d'un CV adapté. <see cref="Status"/> : <c>writing</c> (une écriture en cours), <c>ready</c> ou <c>failed</c>. Le texte reste
/// celui de la dernière écriture réussie ; <see cref="ErrorCode"/> dit pourquoi la dernière demande a échoué (crédits rendus).
/// </summary>
public sealed record CoverLetterReadModel(
    Guid TailoredCvId, string Status, string? ErrorCode, string Tone, string Language, string? Body, int Version, DateTimeOffset UpdatedAt);