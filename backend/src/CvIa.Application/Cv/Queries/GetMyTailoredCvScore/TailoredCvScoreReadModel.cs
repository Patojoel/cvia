namespace CvIa.Application.Cv.Queries.GetMyTailoredCvScore;

/// <summary>
/// UC-094 : le score d'un CV adapté et celui du CV global sur la même grille. <see cref="Status"/> : <c>none</c>, <c>computing</c>, <c>ready</c>,
/// <c>outdated</c> ou <c>failed</c>. <see cref="LastValue"/> : le dernier score connu quand celui du moment n'est pas prêt.
/// </summary>
public sealed record TailoredCvScoreReadModel(string Status, int? LastValue, OfferScoreReadModel? Before, OfferScoreReadModel? After);