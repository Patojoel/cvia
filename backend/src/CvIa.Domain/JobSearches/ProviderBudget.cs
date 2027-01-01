namespace CvIa.Domain.JobSearches;

/// <summary>Notre plafond du mois chez le fournisseur et le pire coût d'une recherche, en millionièmes de dollar.</summary>
public sealed record ProviderAllowance(long MonthlyBudgetUsdMicros, long SearchCostUsdMicros)
{
    public static ProviderAllowance Of(decimal monthlyBudgetUsd, decimal searchCostUsd) =>
        new(UsdMicros.Down(monthlyBudgetUsd), UsdMicros.Up(searchCostUsd));
}

/// <summary>
/// UC-121 R10 : la dernière lecture du budget chez le fournisseur. <see cref="RenewsAt"/> : le premier instant du mois suivant chez lui.
/// Les montants sont arrondis contre nous : la dépense vers le haut, la limite vers le bas.
/// </summary>
public sealed record ProviderBudget(string Provider, long LimitUsdMicros, long UsedUsdMicros, DateTimeOffset RenewsAt, DateTimeOffset ReadAt)
{
    public const string Apify = "apify";

    /// <summary>Au-delà, une recherche jamais terminée ne compte plus : sa tâche est morte.</summary>
    public static readonly TimeSpan PendingSearchCountsFor = TimeSpan.FromHours(24);

    private static readonly TimeSpan KnownFor = TimeSpan.FromHours(24);

    // Le fournisseur compte une dépense avec un peu de retard.
    private static readonly TimeSpan ReportingDelay = TimeSpan.FromMinutes(10);

    public static ProviderBudget Read(decimal limitUsd, decimal usedUsd, DateTimeOffset renewsAt, DateTimeOffset readAt) =>
        new(Apify, UsdMicros.Down(limitUsd), UsdMicros.Up(usedUsd), renewsAt, readAt);

    /// <summary>Les recherches lancées depuis ce moment ne sont peut-être pas dans la dépense lue.</summary>
    public DateTimeOffset CountsSearchesFrom => ReadAt - ReportingDelay;

    public DateOnly ReopensOn => DateOnly.FromDateTime(RenewsAt.UtcDateTime);

    /// <summary>Une lecture vieille d'un jour, ou d'avant le renouvellement, ne dit plus ce qu'il reste.</summary>
    public bool IsKnownAt(DateTimeOffset now) => now - ReadAt <= KnownFor && now < RenewsAt;

    /// <summary>Le reste, moins le pire coût des recherches pas encore comptées, paie-t-il une recherche entière ?</summary>
    public bool Covers(ProviderAllowance allowance, int launched) => Left(allowance, launched) >= allowance.SearchCostUsdMicros;

    private long Month(ProviderAllowance allowance) => Math.Min(LimitUsdMicros, allowance.MonthlyBudgetUsdMicros);

    private long Left(ProviderAllowance allowance, int launched) =>
        Month(allowance) - UsedUsdMicros - (launched * allowance.SearchCostUsdMicros);
}

/// <summary>Un montant absurde reste dans un <c>long</c>, et toujours contre nous.</summary>
internal static class UsdMicros
{
    private const decimal PerUsd = 1_000_000m;
    private const decimal MostUsd = 1_000_000m;

    /// <summary>Une limite : vers le bas ; négative, elle ne permet rien.</summary>
    public static long Down(decimal usd) => (long)decimal.Floor(Math.Clamp(usd, 0, MostUsd) * PerUsd);

    /// <summary>Une dépense : vers le haut ; négative, elle est illisible et compte comme la plus grande.</summary>
    public static long Up(decimal usd) => (long)decimal.Ceiling((usd < 0 ? MostUsd : Math.Min(usd, MostUsd)) * PerUsd);
}