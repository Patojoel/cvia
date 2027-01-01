using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobCatalog.Queries.GetJobCatalogOverview;

/// <summary>Le nombre de sources à chaque étape.</summary>
public sealed record JobSourceStepCountsReadModel(int ToCheck, int Active, int Stopped, int Broken, int Discarded);

/// <summary>Un pays préparé.</summary>
/// <param name="CountryCode">Code ISO à deux lettres.</param>
/// <param name="Position">Ordre de passage de nuit.</param>
/// <param name="ReadySince">Vide tant que le pays n'est pas prêt.</param>
/// <param name="Sources">Nombre de sources par étape.</param>
/// <param name="OpenPostings">Annonces ouvertes.</param>
/// <param name="NewPostings">Annonces entrées la dernière nuit.</param>
/// <param name="UndatedShare">Part des annonces ouvertes sans date de parution, de 0 à 1 ; vide sans annonce.</param>
public sealed record PreparedCountryReadModel(
    string CountryCode,
    int Position,
    DateTimeOffset? ReadySince,
    JobSourceStepCountsReadModel Sources,
    int OpenPostings,
    int NewPostings,
    double? UndatedShare);

/// <summary>Une source dont la lecture de la dernière nuit a échoué ou a été refusée.</summary>
/// <param name="SourceId">La source.</param>
/// <param name="Name">Son nom : à afficher comme du texte.</param>
/// <param name="CountryCode">Son pays.</param>
/// <param name="Reason">Pourquoi, un code.</param>
/// <param name="FailedNights">Nuits de suite en échec.</param>
/// <param name="LastReadOn">Dernière lecture réussie.</param>
public sealed record NightFailureReadModel(
    Guid SourceId, string Name, string CountryCode, string? Reason, int FailedNights, DateOnly? LastReadOn);

/// <summary>Le rapport de la dernière nuit.</summary>
/// <param name="Night">La nuit.</param>
/// <param name="StartedAt">Début.</param>
/// <param name="EndedAt">Fin ; vide tant qu'une lecture n'est pas finie.</param>
/// <param name="SourcesRead">Sources dont la liste a été lue.</param>
/// <param name="SourcesPlanned">Sources prises.</param>
/// <param name="Added">Annonces nouvelles.</param>
/// <param name="Updated">Annonces modifiées.</param>
/// <param name="Removed">Annonces retirées.</param>
/// <param name="Duplicates">Annonces en double.</param>
/// <param name="Money">Annonces refusées : elles demandent de l'argent.</param>
/// <param name="Waiting">Pages remises à la nuit suivante.</param>
/// <param name="AiReadings">Annonces lues par l'IA cette nuit, celles que le plafond compte.</param>
/// <param name="MaxAiReadings">Le plafond.</param>
/// <param name="AiCostUsdMicros">Le coût de la nuit en micro-dollars, titres classés compris ; vide si aucun n'est connu.</param>
/// <param name="Failures">20 au plus, les plus longues pannes d'abord.</param>
public sealed record LastNightReadModel(
    DateOnly Night,
    DateTimeOffset StartedAt,
    DateTimeOffset? EndedAt,
    int SourcesRead,
    int SourcesPlanned,
    int Added,
    int Updated,
    int Removed,
    int Duplicates,
    int Money,
    int Waiting,
    int AiReadings,
    int MaxAiReadings,
    long? AiCostUsdMicros,
    IReadOnlyList<NightFailureReadModel> Failures);

/// <summary>Le budget du mois chez Apify, en dollars.</summary>
/// <param name="LimitUsd">La plus petite de la limite d'Apify et de la nôtre.</param>
/// <param name="UsedUsd">Dépense lue chez Apify.</param>
/// <param name="RemainingUsd">Limite moins dépense, moins le pire coût des recherches pas encore comptées ; jamais négatif.</param>
/// <param name="RenewsAt">Quand la dépense repart de zéro.</param>
/// <param name="ReadAt">Quand la dépense a été lue.</param>
public sealed record ApifyBudgetReadModel(
    decimal LimitUsd, decimal UsedUsd, decimal RemainingUsd, DateTimeOffset RenewsAt, DateTimeOffset ReadAt)
{
    private const decimal MicrosPerUsd = 1_000_000m;

    /// <summary><c>launched</c> : les recherches lancées que la dépense lue ne compte pas encore.</summary>
    public static ApifyBudgetReadModel Of(ProviderBudget budget, ProviderAllowance allowance, int launched)
    {
        ArgumentNullException.ThrowIfNull(budget);
        ArgumentNullException.ThrowIfNull(allowance);
        var limit = Math.Min(budget.LimitUsdMicros, allowance.MonthlyBudgetUsdMicros);
        var remaining = Math.Max(0, limit - budget.UsedUsdMicros - (launched * allowance.SearchCostUsdMicros));
        return new ApifyBudgetReadModel(
            limit / MicrosPerUsd, budget.UsedUsdMicros / MicrosPerUsd, remaining / MicrosPerUsd, budget.RenewsAt, budget.ReadAt);
    }
}

/// <summary>UC-122 R6 : ce qui demande un geste. Chaque champ est vide quand il ne s'applique pas.</summary>
/// <param name="Kind">`source_broken`, `source_discarded`, `country_below`, `ai_cap_reached`, `apify_low` ou `no_reading`.</param>
/// <param name="CountryCode">Le pays.</param>
/// <param name="SourceId">La source.</param>
/// <param name="SourceName">Son nom : à afficher comme du texte.</param>
/// <param name="Reason">Pourquoi, un code.</param>
/// <param name="LastReadOn">Dernière lecture réussie de la source.</param>
public sealed record JobCatalogTodoReadModel(
    string Kind, string? CountryCode = null, Guid? SourceId = null, string? SourceName = null, string? Reason = null,
    DateOnly? LastReadOn = null);

/// <summary>Le suivi de la base d'annonces.</summary>
/// <param name="Countries">Les pays préparés, dans l'ordre de passage.</param>
/// <param name="Apify">Vide si le budget est inconnu : aucun fournisseur, jamais lu, ou lecture périmée.</param>
/// <param name="Todo">Ce qui est à traiter, le plus urgent d'abord.</param>
/// <param name="LastNight">Vide tant qu'aucune nuit n'a tourné.</param>
public sealed record JobCatalogOverviewReadModel(
    IReadOnlyList<PreparedCountryReadModel> Countries, ApifyBudgetReadModel? Apify, IReadOnlyList<JobCatalogTodoReadModel> Todo,
    LastNightReadModel? LastNight);