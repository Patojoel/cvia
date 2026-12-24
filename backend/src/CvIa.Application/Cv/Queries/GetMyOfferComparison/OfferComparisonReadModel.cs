using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Queries.GetMyOfferComparison;

/// <summary>
/// UC-068 : <see cref="Status"/> vaut <c>none</c>, <c>comparing</c>, <c>ready</c>, <c>outdated</c> (l'offre ou le CV a changé) ou <c>failed</c>.
/// Prête : les demandes, les réponses déjà données, les entreprises du CV où situer un oui, et si l'offre est loin du CV (R8).
/// </summary>
public sealed record OfferComparisonReadModel(
    string Status, IReadOnlyList<OfferDemand> Demands, IReadOnlyList<OfferAnswerReadModel> Answers, IReadOnlyList<string> Places, bool IsFar);

/// <summary>Une réponse : <c>often</c>, <c>some</c> ou <c>never</c>, et l'entreprise choisie (vide : ailleurs).</summary>
public sealed record OfferAnswerReadModel(string Demand, string Level, string Place);