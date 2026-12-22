using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Queries.GetMyCvDraft;

/// <summary>UC-031 : le brouillon du parcours ; vide (<paramref name="UpdatedAt"/> nul) s'il n'a pas commencé.</summary>
/// <param name="Document">Les réponses déjà données.</param>
/// <param name="Step">La question atteinte (vide si le parcours n'a pas commencé).</param>
/// <param name="UpdatedAt">Dernier enregistrement, ou null.</param>
public sealed record CvDraftReadModel(CvDocument Document, string Step, DateTimeOffset? UpdatedAt);