using CvIa.Domain.Cv.Errors;
using CvIa.Domain.Shared;

namespace CvIa.Domain.Cv;

/// <summary>Une demande de l'offre telle que lue par l'assistant ; <see cref="Evidence"/> : les repères du CV qui la prouvent.</summary>
public sealed record OfferDemandProposal(string Label, IReadOnlyList<string> Evidence, string Question, string Statement, string HelpStatement);

/// <summary>
/// UC-068 : une demande de l'offre, trouvée dans le CV (<see cref="FoundIn"/> : la section, <see cref="FoundAt"/> : l'entreprise ou l'école),
/// ou à préciser par une question. Un oui écrit <see cref="Statement"/>, un « un peu » <see cref="HelpStatement"/> ; vides : la compétence seule.
/// </summary>
public sealed record OfferDemand(string Label, string FoundIn, string FoundAt, string Question, string Statement, string HelpStatement)
{
    public bool IsFound => FoundIn.Length > 0;
}

/// <summary>Une réponse du candidat ; <see cref="Statement"/> : la phrase entrée dans son CV global, vide sinon.</summary>
public sealed record OfferAnswer(string Demand, string Level, string Place, string Statement, DateTimeOffset AnsweredAt);

/// <summary>
/// Une réponse envoyée : la demande, le niveau, l'entreprise du poste (vide : ailleurs) et la phrase que le candidat a lue avant de confirmer
/// (vide pour « jamais »).
/// </summary>
public sealed record GivenAnswer(string Demand, string Level, string Place, string Statement);

/// <summary>Les niveaux de réponse. Stocké en base : un contrat qui ne se renomme pas.</summary>
public static class OfferAnswerLevels
{
    public const string Often = "often";
    public const string Some = "some";
    public const string Never = "never";

    public static readonly IReadOnlyList<string> All = [Often, Some, Never];
}

/// <summary>
/// UC-068 : une offre comparée au CV global, et les réponses du candidat. Identifiée par l'offre. <see cref="SourceHash"/> : l'empreinte de
/// l'offre et du CV comparés ; différente de celle du moment, la comparaison est à refaire (R10).
/// </summary>
public sealed class OfferComparison : AggregateRoot
{
    private readonly List<OfferAnswer> _answers;

    private OfferComparison(Guid offerId, Guid userId, Guid jobId, string sourceHash, DateTimeOffset requestedAt)
        : base(offerId)
    {
        UserId = userId;
        JobId = jobId;
        SourceHash = sourceHash;
        RequestedAt = requestedAt;
        _answers = [];
    }

    private OfferComparison(
        Guid offerId, Guid userId, Guid jobId, string sourceHash, DateTimeOffset requestedAt, IReadOnlyList<OfferDemand>? demands,
        IEnumerable<OfferAnswer> answers, int version)
        : base(offerId, version)
    {
        UserId = userId;
        JobId = jobId;
        SourceHash = sourceHash;
        RequestedAt = requestedAt;
        Demands = demands;
        _answers = answers.ToList();
    }

    public Guid UserId { get; }

    public Guid JobId { get; private set; }

    public string SourceHash { get; private set; }

    public DateTimeOffset RequestedAt { get; private set; }

    /// <summary><c>null</c> tant que la comparaison n'est pas faite.</summary>
    public IReadOnlyList<OfferDemand>? Demands { get; private set; }

    public IReadOnlyList<OfferAnswer> Answers => _answers;

    /// <summary>R8 : moins d'une demande sur trois trouvée, et au moins trois à préciser.</summary>
    public bool IsFar => OfferComparisonRules.IsFar(Demands ?? []);

    /// <summary>
    /// Les demandes ni trouvées ni confirmées, et toute réponse « jamais », même pendant une nouvelle comparaison : le CV adapté n'en parle
    /// pas (R6).
    /// </summary>
    public IReadOnlyList<string> Absent =>
        (Demands ?? []).Where(d => !d.IsFound && !_answers.Exists(a => a.Demand == d.Label && a.Level != OfferAnswerLevels.Never))
        .Select(d => d.Label)
        .Concat(_answers.Where(a => a.Level == OfferAnswerLevels.Never && !(Demands ?? []).Any(d => d.IsFound && d.Label == a.Demand)).Select(a => a.Demand))
        .Distinct(StringComparer.Ordinal)
        .ToList();

    /// <summary>Les phrases entrées au CV par une réponse.</summary>
    public IReadOnlyList<ConfirmedLine> Confirmed =>
        _answers.Where(a => a.Statement.Length > 0).Select(a => new ConfirmedLine(a.Statement, a.Level)).ToList();

    public static OfferComparison Request(Guid offerId, Guid userId, Guid jobId, string sourceHash, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(jobId, Guid.Empty);
        ArgumentException.ThrowIfNullOrEmpty(sourceHash);
        return new OfferComparison(offerId, userId, jobId, sourceHash, now);
    }

    public static OfferComparison Restore(
        Guid offerId, Guid userId, Guid jobId, string sourceHash, DateTimeOffset requestedAt, IReadOnlyList<OfferDemand>? demands,
        IEnumerable<OfferAnswer> answers, int version) =>
        new(offerId, userId, jobId, sourceHash, requestedAt, demands, answers, version);

    /// <summary>R10 : l'offre ou le CV a changé, ou la comparaison a échoué : elle se refait. Les réponses restent.</summary>
    public void Restart(Guid jobId, string sourceHash, DateTimeOffset now)
    {
        JobId = jobId;
        SourceHash = sourceHash;
        RequestedAt = now;
        Demands = null;
    }

    public void Fill(IReadOnlyList<OfferDemand> demands) => Demands = demands;

    /// <summary>
    /// R3 : enregistre les réponses. Une demande inconnue ou déjà trouvée, un niveau inconnu ou une entreprise absente du CV :
    /// <see cref="OfferAnswersInvalid"/>. Une autre phrase que celle à écrire (R4) : <see cref="OfferComparisonOutdated"/>. Rend les réponses
    /// ajoutées. Un oui déjà écrit dans le CV ne se reprend pas ici : il se corrige dans le CV.
    /// </summary>
    public IReadOnlyList<OfferAnswer> Answer(IReadOnlyList<GivenAnswer> given, CvDocument cv, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(given);
        ArgumentNullException.ThrowIfNull(cv);
        var added = new List<OfferAnswer>();
        foreach (var answer in given)
        {
            var demand = (Demands ?? []).FirstOrDefault(d => d.Label == answer.Demand && !d.IsFound) ?? throw new OfferAnswersInvalid();
            var place = answer.Level == OfferAnswerLevels.Never ? "" : answer.Place;
            if (!OfferAnswerLevels.All.Contains(answer.Level) || (place.Length > 0 && !cv.Experiences.Any(job => job.Company == place)))
            {
                throw new OfferAnswersInvalid();
            }

            if (_answers.Exists(a => a.Demand == demand.Label && a.Level != OfferAnswerLevels.Never))
            {
                continue;
            }

            var shown = answer.Level switch
            {
                OfferAnswerLevels.Often => demand.Statement,
                OfferAnswerLevels.Some => demand.HelpStatement,
                _ => "",
            };
            if (answer.Level != OfferAnswerLevels.Never && answer.Statement != shown)
            {
                throw new OfferComparisonOutdated();
            }

            var kept = new OfferAnswer(demand.Label, answer.Level, place, place.Length == 0 ? "" : shown, now);
            _answers.RemoveAll(a => a.Demand == demand.Label);
            _answers.Add(kept);
            added.Add(kept);
        }

        return added;
    }

    /// <summary>
    /// R5 : le CV global avec ces réponses (la phrase au poste choisi, la compétence), sans doublon ni dépassement. Seulement les réponses qu'on
    /// vient de donner : une phrase que le candidat a retirée de son CV depuis ne revient pas.
    /// </summary>
    public static CvDocument AddAnswersTo(CvDocument cv, IReadOnlyList<OfferAnswer> answers)
    {
        ArgumentNullException.ThrowIfNull(cv);
        ArgumentNullException.ThrowIfNull(answers);
        foreach (var answer in answers.Where(a => a.Level != OfferAnswerLevels.Never))
        {
            var job = answer.Statement.Length == 0 ? -1 : cv.Experiences.ToList().FindIndex(e => e.Company == answer.Place);
            if (job >= 0 && cv.Experiences[job].Missions.Count < CvDocumentRules.MaxMissions && !cv.Experiences[job].Missions.Contains(answer.Statement))
            {
                cv = cv with
                {
                    Experiences = cv.Experiences.Select((e, i) => i == job ? e with { Missions = [.. e.Missions, answer.Statement] } : e).ToList(),
                };
            }

            var name = TailoredCvRules.Normalize(answer.Demand);
            if (cv.Skills.Count < CvDocumentRules.MaxTags && cv.Skills.All(skill => TailoredCvRules.Normalize(skill) != name))
            {
                cv = cv with { Skills = [.. cv.Skills, answer.Demand] };
            }
        }

        return cv;
    }

    /// <summary>Le CV tel qu'il était avant les réponses : le score « avant » se calcule dessus.</summary>
    public CvDocument WithoutAnswers(CvDocument cv)
    {
        ArgumentNullException.ThrowIfNull(cv);
        var confirmed = _answers.Where(a => a.Level != OfferAnswerLevels.Never).ToList();
        return cv with
        {
            Experiences = cv.Experiences.Select(e => e with { Missions = e.Missions.Where(m => !confirmed.Exists(a => a.Statement == m)).ToList() }).ToList(),
            Skills = cv.Skills.Where(skill => !confirmed.Exists(a => a.Demand == skill)).ToList(),
        };
    }

    /// <summary>Après des réponses, la comparaison vaut pour le CV enrichi : elle n'est pas à refaire.</summary>
    public void Follow(string sourceHash) => SourceHash = sourceHash;
}

public interface IOfferComparisonRepository
{
    Task<OfferComparison?> FindOfOwner(Guid userId, Guid offerId, CancellationToken cancellationToken);

    Task Save(OfferComparison comparison, CancellationToken cancellationToken);

    /// <summary>UC-037 : les comparaisons citent le CV ; elles partent avec lui.</summary>
    Task DeleteOfOwner(Guid userId, CancellationToken cancellationToken);
}