using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;

using CvIa.Domain.Cv;
using CvIa.Domain.JobSearches.Errors;

namespace CvIa.Domain.JobSearches;

/// <summary>
/// UC-096, UC-112 : ce qu'on cherche. Tout part chez le fournisseur (R11), sauf <see cref="TailoredCvId"/>, vide pour le CV global.
/// <see cref="Town"/> vide = tout le pays ; <see cref="CountryCode"/> vide = partout dans le monde, à distance seulement.
/// </summary>
public sealed record JobSearchQuery(string Job, string Town, string CountryCode, string Language, Guid? TailoredCvId)
{
    /// <summary>UC-112 R1 : combien d'offres le candidat veut. Les demandes d'avant n'en disent rien : 10.</summary>
    public int Offers { get; init; } = JobSearchRules.FewestOffers;

    /// <summary>UC-112 R5 : seulement des offres en télétravail.</summary>
    public bool IsRemote { get; init; }

    /// <summary>UC-112 R6 : la période des annonces, bornes comprises ; vide = les 30 derniers jours.</summary>
    public DateOnly? From { get; init; }

    public DateOnly? To { get; init; }

    /// <summary>Le candidat a choisi ses dates : une annonce sans date passe alors après les autres (R7).</summary>
    [JsonIgnore]
    public bool HasPeriod => From is not null || To is not null;

    /// <summary>La plus ancienne date de parution gardée.</summary>
    public DateOnly Since(DateOnly today) => From ?? today.AddDays(-JobSearchRules.MaxAgeDays);

    /// <summary>R10 : deux recherches au même résumé sont la même recherche, quels que soient la casse, les accents et les pluriels.</summary>
    public string Hash()
    {
        var text = string.Join('|', string.Join(' ', CvWords.Of(Job)), string.Join(' ', CvWords.Of(Town)), CountryCode, Language, TailoredCvId,
            Offers, IsRemote, Day(From), Day(To));
        return Sha(text);
    }

    /// <summary>
    /// UC-121 R13 : dans un pays prêt, la même recherche est le même métier au même endroit sur la même période : ni le nombre d'offres,
    /// ni la langue, ni le CV ne changent les annonces.
    /// </summary>
    public string ReadyHash() => Sha(string.Join(
        '|', "base", string.Join(' ', CvWords.Of(Job)), string.Join(' ', CvWords.Of(Town)), CountryCode, IsRemote, Day(From), Day(To)));

    private static string Day(DateOnly? date) => date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "";

    private static string Sha(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
}

/// <summary>
/// Les recherches d'un compte : sur 24 heures, celles restées sans résultat ou encore en cours sur 24 heures, et sur 30 jours.
/// <paramref name="OffersInMonth"/> : les offres données sur 30 jours, plus celles demandées par une recherche encore en cours.
/// </summary>
public sealed record JobSearchCounts(int InDay, int EmptyInDay, int OffersInMonth, int PendingInDay = 0, int EmptyInMonth = 0);

/// <summary>UC-112 R1 : <paramref name="Offers"/> offres demandées, <paramref name="Credits"/> crédits réservés.</summary>
public sealed record JobSearchPrice(int Offers, int Credits);

/// <summary>UC-096, UC-112 : le prix et les bornes d'une recherche.</summary>
public static class JobSearchRules
{
    public const int FewestOffers = 10;

    public const int MostOffers = 20;

    /// <summary>R2 : un crédit paie deux offres.</summary>
    private const int OffersPerCredit = 2;

    /// <summary>UC-112 R1 (user, 2026-12-28) : 10 offres pour 5 crédits, 20 pour 10.</summary>
    public static readonly IReadOnlyList<JobSearchPrice> Prices = [new(FewestOffers, PriceOf(FewestOffers)), new(MostOffers, PriceOf(MostOffers))];

    /// <summary>UC-096 R5 : sans période choisie, les annonces de moins de 30 jours.</summary>
    public const int MaxAgeDays = 30;

    /// <summary>UC-112 R6 : on remonte à 2 mois au plus ; au-delà, une annonce est presque toujours fermée.</summary>
    public const int MaxPeriodDays = 60;

    /// <summary>R13 : 10 recherches sur les dernières 24 heures, par compte.</summary>
    public const int DailyLimit = 10;

    /// <summary>R13, UC-121 R14 : 300 offres par compte sur 30 jours ; le budget du service est commun à tous.</summary>
    public const int MonthlyOffers = 300;

    /// <summary>UC-121 R6 : un tri raté se redemande 3 fois au plus : il est gratuit pour le candidat, pas pour nous.</summary>
    public const int MaxRankingRetries = 3;

    /// <summary>R13 : 3 recherches sans résultat, ou en panne, par jour. Leurs crédits sont rendus, mais le fournisseur a pu être payé.</summary>
    public const int DailyEmptyLimit = 3;

    /// <summary>R13 : 10 recherches sans résultat sur 30 jours.</summary>
    public const int MonthlyEmptyLimit = 10;

    /// <summary>R10 et R13 : la même recherche se rouvre pendant 24 heures ; les recherches du jour se comptent sur 24 heures.</summary>
    public static readonly TimeSpan Day = TimeSpan.FromHours(24);

    /// <summary>R13 : la durée sur laquelle se comptent les limites du mois et le budget du service.</summary>
    public static readonly TimeSpan Month = TimeSpan.FromDays(30);

    /// <summary>UC-112 R10 (user, 2026-12-28) : une recherche et ses offres s'effacent après 2 mois.</summary>
    public static readonly TimeSpan KeepFor = TimeSpan.FromDays(60);

    private const int MaxJob = 80;
    private const int MaxTown = 60;

    /// <summary>« Responsable des ressources humaines et de la paie » en a 4 ; au-delà, ce n'est plus un métier.</summary>
    private const int MaxJobWords = 6;

    /// <summary>« Comptable niveau 2 » passe, un numéro de téléphone non.</summary>
    private const int MaxDigits = 4;

    /// <summary>UC-112 R2 : le prix de <paramref name="offers"/> offres trouvées, arrondi au crédit du dessus.</summary>
    public static int PriceOf(int offers) => (offers + OffersPerCredit - 1) / OffersPerCredit;

    /// <summary>
    /// UC-121 R3 : ce qu'on peut acheter quand notre base a <paramref name="found"/> offres : les tarifs atteints, et le total s'il est
    /// entre les deux.
    /// </summary>
    public static IReadOnlyList<JobSearchPrice> PricesFor(int found)
    {
        var given = Math.Min(found, MostOffers);
        List<JobSearchPrice> prices = [.. Prices.Where(price => price.Offers <= given)];
        if (given > 0 && prices.LastOrDefault()?.Offers != given)
        {
            prices.Add(new JobSearchPrice(given, PriceOf(given)));
        }

        return prices;
    }

    /// <summary>
    /// UC-121 R8 : ce qu'on peut chercher ailleurs après <paramref name="given"/> offres données, et au plus pour combien. Le total visé est
    /// 10 sous 10 offres, sinon 20 ; le prix se calcule sur le total. 0 et 0 quand rien ne manque, ou quand ce qui manque ne coûterait rien
    /// de plus : le fournisseur serait payé pour rien.
    /// </summary>
    public static JobSearchPrice ElsewhereFor(int given)
    {
        var aim = given < FewestOffers ? FewestOffers : MostOffers;
        var credits = given < aim ? PriceOf(aim) - PriceOf(given) : 0;
        return credits > 0 ? new JobSearchPrice(aim - given, credits) : new JobSearchPrice(0, 0);
    }

    /// <summary>
    /// UC-121 R8 : une recherche se complète pendant 30 jours. Plus vieille, les offres payées s'effaceraient avec elle peu après
    /// (<see cref="KeepFor"/>). Et sa période doit encore chercher des annonces de <see cref="MaxPeriodDays"/> jours au plus.
    /// </summary>
    public static bool CanComplete(DateTimeOffset requestedAt, DateOnly? to, DateTimeOffset now) =>
        now - requestedAt <= Month && (to is not { } last || last >= DateOnly.FromDateTime(now.UtcDateTime).AddDays(-MaxPeriodDays));

    /// <summary>
    /// UC-112 : le nombre d'offres est au tarif (R1), le pays existe (R3), « partout » ne vaut que pour le télétravail (R5), et la période
    /// tient dans les 2 derniers mois (R6). Demain est permis : il est déjà demain à l'est du méridien de Greenwich.
    /// </summary>
    public static JobSearchQuery CheckScope(JobSearchQuery query, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(query);
        return HasPlaceAndPeriod(query, today) && Prices.Any(price => price.Offers == query.Offers) ? query : throw new JobSearchInvalid();
    }

    /// <summary>UC-121 R3 : dans notre base, on achète de 1 à 20 offres, sur les mêmes lieux et périodes.</summary>
    public static JobSearchQuery CheckPurchase(JobSearchQuery query, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(query);
        return HasPlaceAndPeriod(query, today) && query.Offers is >= 1 and <= MostOffers ? query : throw new JobSearchInvalid();
    }

    private static bool HasPlaceAndPeriod(JobSearchQuery query, DateOnly today)
    {
        var isPlace = query.CountryCode.Length == 0 ? query.IsRemote && query.Town.Length == 0 : Countries.Exists(query.CountryCode);
        var isPeriod = !query.HasPeriod
            || (query is { From: { } from, To: { } to } && from <= to && to <= today.AddDays(1) && from >= today.AddDays(-MaxPeriodDays));
        return isPlace && isPeriod;
    }

    /// <summary>R12 : un métier et une ville, sans adresse, sans lien et sans numéro : ce champ libre part chez un tiers.</summary>
    public static JobSearchQuery Check(JobSearchQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        var job = Clean(query.Job, MaxJob);
        var town = Clean(query.Town, MaxTown);
        var isAsked = CvWords.Of(job).Count() is > 0 and <= MaxJobWords && (town.Length > 0 || string.IsNullOrWhiteSpace(query.Town));
        return isAsked ? query with { Job = job, Town = town } : throw new JobSearchInvalid();
    }

    /// <summary>
    /// R13 : refuse la 11e recherche du jour, au-delà de 300 offres sur le mois, et après 3 recherches vides ou en cours dans le jour, ou 10 vides dans le mois.
    /// Une recherche en cours peut finir vide : sans la compter, des demandes lancées ensemble passeraient toutes.
    /// </summary>
    /// <param name="done">Ce que le compte a déjà demandé et reçu.</param>
    /// <param name="asked">Les offres demandées : elles comptent aussi, sinon la 299e en laisserait passer 20.</param>
    public static void CheckLimits(JobSearchCounts done, int asked)
    {
        ArgumentNullException.ThrowIfNull(done);
        if (done.InDay >= DailyLimit)
        {
            throw new JobSearchDailyLimit();
        }

        CheckElsewhereLimits(done, asked);
    }

    /// <summary>
    /// UC-121 R8 : compléter une recherche n'en fait pas une de plus dans le jour, mais le fournisseur est payé : les limites des
    /// recherches vides et des 300 offres tiennent.
    /// </summary>
    public static void CheckElsewhereLimits(JobSearchCounts done, int asked)
    {
        ArgumentNullException.ThrowIfNull(done);
        if (done.EmptyInDay + done.PendingInDay >= DailyEmptyLimit || done.EmptyInMonth + done.PendingInDay >= MonthlyEmptyLimit)
        {
            throw new JobSearchEmptyLimit();
        }

        if (done.OffersInMonth + asked > MonthlyOffers)
        {
            throw new JobSearchMonthlyLimit();
        }
    }

    /// <summary>
    /// UC-121 R14 : les mêmes limites du jour et des 30 jours pour notre base, sans celle des recherches vides, qui protège le
    /// fournisseur.
    /// </summary>
    /// <returns>Les offres qu'on peut encore donner à ce compte, <paramref name="asked"/> au plus.</returns>
    public static int OffersAllowed(JobSearchCounts done, int asked)
    {
        ArgumentNullException.ThrowIfNull(done);
        if (done.InDay >= DailyLimit)
        {
            throw new JobSearchDailyLimit();
        }

        var left = MonthlyOffers - done.OffersInMonth;
        return left > 0 ? Math.Min(asked, left) : throw new JobSearchMonthlyLimit();
    }

    /// <summary>UC-121 R6 : on ne redemande qu'un tri raté, <see cref="MaxRankingRetries"/> fois au plus.</summary>
    public static void CheckRankingRetry(bool lastFailed, int rankings)
    {
        if (!lastFailed)
        {
            throw new JobSearchRankingDone();
        }

        if (rankings > MaxRankingRetries)
        {
            throw new JobSearchRankingLimit();
        }
    }

    /// <summary>Le texte s'il peut servir de métier à chercher, vide sinon.</summary>
    public static string Searchable(string text) => Clean(text, MaxJob);

    /// <summary>
    /// Des lettres, des chiffres simples et la ponctuation d'un nom de métier ; le reste devient une espace. Un tiret en tête de mot, un
    /// guillemet ou une parenthèse changerait le sens de la recherche chez le fournisseur.
    /// </summary>
    private static string Clean(string text, int max)
    {
        var line = SafeText.Line(text, max, numbers: true);
        if (line.Count(char.IsNumber) > MaxDigits)
        {
            return "";
        }

        var plain = string.Concat(line.Select(c => char.IsLetter(c) || char.IsAsciiDigit(c) || c is '\'' or '’' or '-' or '/' or '+' or '#' or '.' or '&' or ',' ? c : ' '));
        return string.Join(' ', plain.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(word => word.TrimStart('-')).Where(word => word.Length > 0));
    }
}