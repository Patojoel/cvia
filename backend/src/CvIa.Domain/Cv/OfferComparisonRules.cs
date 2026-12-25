using CvIa.Domain.Cv.Errors;

namespace CvIa.Domain.Cv;

/// <summary>UC-068 : les limites de la comparaison d'une offre au CV global.</summary>
public static class OfferComparisonRules
{
    /// <summary>Chaque comparaison est un appel IA gratuit.</summary>
    public const int DailyLimit = 40;

    public static readonly TimeSpan DailyWindow = TimeSpan.FromHours(24);

    public static void CheckDailyLimit(int comparisonsInWindow)
    {
        if (comparisonsInWindow >= DailyLimit)
        {
            throw new OfferComparisonDailyLimit();
        }
    }

    /// <summary>R8.</summary>
    public static bool IsFar(IReadOnlyList<OfferDemand> demands)
    {
        ArgumentNullException.ThrowIfNull(demands);
        var found = demands.Count(d => d.IsFound);
        return demands.Count - found >= 3 && found * 3 < demands.Count;
    }
}