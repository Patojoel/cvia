using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Queries.GetMyCvImprovement;

/// <summary>UC-047 : les propositions, à comparer au CV global (E13).</summary>
/// <param name="Id">Identifiant de l'amélioration (celui de la tâche).</param>
/// <param name="Sections">Les sections améliorées : headline, summary, skills, projects, volunteering, interests.</param>
/// <param name="Proposals">Une ou deux variantes : le CV complet, où seules ces sections changent.</param>
public sealed record CvImprovementReadModel(Guid Id, IReadOnlyList<string> Sections, IReadOnlyList<CvDocument> Proposals);