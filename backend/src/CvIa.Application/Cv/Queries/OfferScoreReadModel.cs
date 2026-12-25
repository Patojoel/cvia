using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Queries;

/// <summary>
/// UC-094 : le score sur 100, ses parties (<c>demands</c>, <c>experience</c>, <c>diploma</c>), chaque demande avec son niveau (<c>proven</c>,
/// <c>reworded</c>, <c>partial</c>, <c>absent</c>) et la ligne du CV qui la prouve, l'expérience et le diplôme demandés.
/// </summary>
public sealed record OfferScoreReadModel(
    int Value, IReadOnlyList<OfferScorePart> Parts, IReadOnlyList<OfferDemand> Demands, OfferExperience? Experience, OfferDiploma? Diploma)
{
    public static OfferScoreReadModel Of(OfferScore score)
    {
        ArgumentNullException.ThrowIfNull(score);
        return new OfferScoreReadModel(score.Value(), score.Parts(), score.Demands, score.Experience, score.Diploma);
    }
}