using System.Text.RegularExpressions;

using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobSearches.Errors;

namespace CvIa.Domain.JobSearches;

/// <summary>
/// UC-121 R1 et R2 : ce que le compte et la liste de notre base demandent. <see cref="AnyOf"/> : les métiers connus, un seul suffit.
/// <see cref="OrAllOf"/> : pour un nom appris de l'IA, les mots du titre valent aussi ; il ne cache donc aucune annonce déjà trouvée.
/// <see cref="AllOf"/> : les mots d'un métier jamais vu et la ville, tous exigés.
/// </summary>
public sealed record OpenPostingsCriteria(
    IReadOnlyList<string> Countries, bool IsRemote, IReadOnlyList<string> AnyOf, IReadOnlyList<string> OrAllOf,
    IReadOnlyList<string> AllOf, DateOnly From, DateOnly To, DateOnly Today)
{
    /// <summary>UC-121 A1 : seulement les annonces entrées cette nuit-là.</summary>
    public DateOnly? AddedOn { get; init; }

    /// <summary>UC-103 R1 : ce contrat, ou aucun contrat écrit. Une annonce qui n'en nomme que d'autres est écartée. Vide : tous.</summary>
    public string ContractType { get; init; } = "";

    /// <summary>Seulement parmi ces annonces.</summary>
    public IReadOnlyList<Guid>? Only { get; init; }

    /// <summary>Ces annonces-là, tant qu'elles sont ouvertes et que le compte ne les a pas.</summary>
    public static OpenPostingsCriteria Among(IReadOnlyList<Guid> ids, string countryCode, DateOnly today) =>
        new([countryCode], IsRemote: false, [], [], [], DateOnly.MinValue, DateOnly.MaxValue, today) { Only = ids };

    public static OpenPostingsCriteria Of(
        JobSearchQuery query, IReadOnlyList<string> countries, IReadOnlyDictionary<string, KnownTradeName> names, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(names);
        // La tête du titre, comme pour les annonces ; une tête vide ne doit pas tout ramener.
        var head = TradeFinder.Keys(query.Job) is [var longest, ..] ? longest.Split(' ') : CatalogWords.Of(query.Job);
        List<string> words = head.Count == 0 ? throw new JobSearchInvalid() : [.. head.Distinct().Select(CatalogSearchWords.Word)];
        var known = TradeFinder.Known(query.Job, names);
        List<string> anyOf = [.. TradeFinder.Find(query.Job, names).Select(CatalogSearchWords.Trade)];
        List<string> allOf = known is null ? words : [];

        // Une ville écrite et pas comprise se refuse : ignorée, elle ferait payer des offres de tout le pays.
        if (query.Town.Length > 0)
        {
            allOf.Add(CatalogSearchWords.Town(query.Town) ?? throw new JobSearchInvalid());
        }

        // Sans date de fin, demain compte : il est déjà demain à l'est du méridien de Greenwich.
        return new OpenPostingsCriteria(
            countries, query.IsRemote, anyOf, known is { IsLearnt: true } ? words : [], allOf, query.Since(today), query.To ?? today.AddDays(1), today);
    }
}

/// <summary>
/// UC-122 R5 : une recherche qui n'a rien trouvé. Des textes libres : sans contact, bornés, en minuscules pour se compter ensemble.
/// </summary>
public sealed partial record EmptySearch(string CountryCode, string Job, string Town)
{
    public const int MaxText = 60;

    /// <summary>Un compte ne remplit pas la liste à volonté.</summary>
    public const int MaxPerDay = 10;

    /// <summary>Un nom que moins de comptes ont cherché ne s'apprend pas : il vaudrait pour tous.</summary>
    public const int AccountsToLearn = 2;

    /// <summary>Les noms de métiers jamais vus qu'une nuit envoie à l'IA.</summary>
    public const int MaxNamesPerNight = 100;

    /// <returns><c>null</c> quand il ne reste rien du métier.</returns>
    public static EmptySearch? Of(string countryCode, string job, string town) =>
        Bounded(job) is { Length: > 0 } kept ? new EmptySearch(countryCode, kept, Bounded(town)) : null;

    /// <returns>Le nom sous lequel apprendre ce métier, ou <c>null</c> s'il n'est pas fait que de lettres.</returns>
    public static string? NameToLearn(string job) =>
        OnlyLetters().IsMatch(job) && TradeFinder.Keys(job) is [var head, ..] ? head : null;

    private static string Bounded(string text)
    {
        var line = string.Join(' ', PostingText.Scrub(text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var lower = line.ToLowerInvariant();
        return JobPostings.Clip(lower, MaxText).TrimEnd();
    }

    [GeneratedRegex(@"^[\p{L}\p{M} '’-]+$", RegexOptions.CultureInvariant)]
    private static partial Regex OnlyLetters();
}

/// <summary>UC-121 R12 : une annonce que ce compte a obtenue, par son empreinte ou par sa marque (<see cref="PostingCopyMarks"/>).</summary>
public sealed record ObtainedPosting(Guid UserId, string Fingerprint, DateTimeOffset ObtainedAt)
{
    /// <summary>
    /// Les marques à garder avec les empreintes. Écrites à part : le même employeur peut avoir le même poste dans deux villes, une marque
    /// déjà là n'est donc pas un double achat.
    /// </summary>
    public static IReadOnlyList<ObtainedPosting> MarksOf(Guid userId, IEnumerable<PostingCopyMarks?> copies, DateTimeOffset at) =>
        [.. copies.OfType<PostingCopyMarks>().Select(copy => copy.Held).Distinct().Select(mark => new ObtainedPosting(userId, mark, at))];
}

public interface IObtainedPostingRepository
{
    /// <summary>Une empreinte déjà là pour ce compte reste telle quelle.</summary>
    /// <returns>Le nombre ajouté.</returns>
    Task<int> AddMissing(IReadOnlyList<ObtainedPosting> postings, CancellationToken cancellationToken);

    Task<bool> HasAny(Guid userId, CancellationToken cancellationToken);

    /// <returns>Parmi ces empreintes, celles que ce compte a déjà.</returns>
    Task<IReadOnlyList<string>> Find(Guid userId, IReadOnlyList<string> fingerprints, CancellationToken cancellationToken);
}

public interface IEmptySearchRepository
{
    /// <summary>Une fois par jour pour la même recherche, et <see cref="EmptySearch.MaxPerDay"/> lignes au plus par compte et par jour.</summary>
    Task Record(Guid id, Guid userId, EmptySearch search, DateOnly day, CancellationToken cancellationToken);
}