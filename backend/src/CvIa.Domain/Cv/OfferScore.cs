namespace CvIa.Domain.Cv;

/// <summary>UC-094 R3 : ce que le CV prouve d'une demande. Stocké en base : un contrat qui ne se renomme pas.</summary>
public static class OfferDemandLevels
{
    /// <summary>Une mission le montre, avec les mots de l'offre.</summary>
    public const string Proven = "proven";

    /// <summary>Une mission le montre, avec d'autres mots.</summary>
    public const string Reworded = "reworded";

    /// <summary>Seulement cité dans les compétences, ou fait en partie.</summary>
    public const string Partial = "partial";

    public const string Absent = "absent";

    /// <summary>Du plus faible au plus fort.</summary>
    public static readonly IReadOnlyList<string> All = [Absent, Partial, Reworded, Proven];

    public static int RankOf(string level) => Math.Max(0, All.ToList().IndexOf(level));

    /// <summary>La part des points d'une demande, en centièmes.</summary>
    public static int ValueOf(string level) => level switch
    {
        Proven => 100,
        Reworded => 70,
        Partial => 40,
        _ => 0,
    };
}

/// <summary>R5 : les années demandées et les mois passés dans des postes du même métier.</summary>
public sealed record OfferExperience(int AskedYears, int Months)
{
    public double Ratio() => Math.Min(1, Months / (12.0 * AskedYears));
}

/// <summary>Le diplôme demandé et celui du CV (années après le bac, -1 : aucun) ; <see cref="Proof"/> : la ligne du CV.</summary>
public sealed record OfferDiploma(int AskedLevel, string AskedField, int Level, bool Fits, string Proof)
{
    /// <summary>Plein : le niveau et le domaine. Moitié : l'un des deux, à un an près pour le niveau.</summary>
    public double Ratio() => Level >= AskedLevel && Fits ? 1 : Level >= AskedLevel || (Fits && Level >= AskedLevel - 1) ? 0.5 : 0;
}

/// <summary>Une partie du score : ses points et son maximum, ramenés sur 100 au total.</summary>
public sealed record OfferScorePart(string Code, int Points, int Max)
{
    public const string Demands = "demands";
    public const string Experience = "experience";
    public const string Diploma = "diploma";
}

/// <summary>
/// UC-094 R4 : le score d'un CV face à une offre. Il ne garde que des faits (niveaux, mois, diplôme) ; le nombre s'en déduit toujours. L'IA ne donne
/// jamais de nombre : une consigne cachée dans une offre ne peut donc pas en imposer un.
/// </summary>
public sealed record OfferScore(IReadOnlyList<OfferDemand> Demands, OfferExperience? Experience, OfferDiploma? Diploma)
{
    private const int DemandsWeight = 70;
    private const int ExperienceWeight = 20;
    private const int DiplomaWeight = 10;
    private const int EssentialWeight = 3;

    /// <summary>Ce que l'offre ne demande pas ne compte pas : le reste est ramené sur 100.</summary>
    public IReadOnlyList<OfferScorePart> Parts()
    {
        var parts = new List<(string Code, int Weight, double Ratio)> { (OfferScorePart.Demands, DemandsWeight, DemandsRatio()) };
        if (Experience is not null)
        {
            parts.Add((OfferScorePart.Experience, ExperienceWeight, Experience.Ratio()));
        }

        if (Diploma is not null)
        {
            parts.Add((OfferScorePart.Diploma, DiplomaWeight, Diploma.Ratio()));
        }

        var total = parts.Sum(part => part.Weight);
        var maxima = parts.Skip(1).Select(part => (int)Math.Round(100.0 * part.Weight / total, MidpointRounding.AwayFromZero)).ToList();
        maxima.Insert(0, 100 - maxima.Sum());
        return parts.Select((part, i) => new OfferScorePart(part.Code, (int)Math.Round(maxima[i] * part.Ratio, MidpointRounding.AwayFromZero), maxima[i])).ToList();
    }

    public int Value() => Parts().Sum(part => part.Points);

    /// <summary>UC-068 : le score une fois les réponses du candidat dans son CV. Un oui situé dans un poste prouve ; sinon il est seulement cité.</summary>
    public OfferScore With(IReadOnlyList<OfferAnswer> answers)
    {
        ArgumentNullException.ThrowIfNull(answers);
        return this with { Demands = Demands.Select(demand => With(demand, answers.FirstOrDefault(a => a.Demand == demand.Label))).ToList() };
    }

    private static OfferDemand With(OfferDemand demand, OfferAnswer? answer)
    {
        if (demand.IsFound || answer is null || answer.Level == OfferAnswerLevels.Never)
        {
            return demand;
        }

        return answer.Statement.Length > 0
            ? demand with
            {
                Level = answer.Level == OfferAnswerLevels.Often ? OfferDemandLevels.Proven : OfferDemandLevels.Partial,
                FoundIn = "experience",
                FoundAt = answer.Place,
                Proof = answer.Statement,
            }
            : demand with { Level = OfferDemandLevels.Partial, FoundIn = "skills", Proof = demand.Label };
    }

    private double DemandsRatio()
    {
        static int WeightOf(OfferDemand demand) => demand.IsEssential ? EssentialWeight : 1;
        var total = Demands.Sum(WeightOf);
        return total == 0 ? 0 : Demands.Sum(demand => WeightOf(demand) * OfferDemandLevels.ValueOf(demand.Level)) / (100.0 * total);
    }
}

/// <summary>Le jugement de l'assistant sur un CV : un verdict par demande de la grille, les postes du même métier et le diplôme.</summary>
public sealed record OfferJudgement(
    IReadOnlyList<DemandVerdict> Verdicts, IReadOnlyList<string> RelatedJobs, string DiplomaLine, int DiplomaLevel, bool DiplomaFits);

/// <summary>
/// Le verdict d'une demande (son numéro dans la grille) : <c>covered</c>, <c>partial</c> ou <c>absent</c>, avec les repères du CV qui le montrent.
/// Absente : la question à poser et les phrases à écrire (UC-068).
/// </summary>
public sealed record DemandVerdict(int Demand, string Verdict, IReadOnlyList<string> Evidence, string Question, string Statement, string HelpStatement)
{
    public const string Covered = "covered";
    public const string Partial = "partial";
}