using System.ComponentModel.DataAnnotations;

namespace CvIa.Infrastructure.JobSearches.Providers;

/// <summary>
/// Section <c>JobSearch:Apify</c> (UC-096, UC-112). Sans <see cref="Token"/>, la recherche d'offres est cachée. Le jeton vit dans
/// <c>dotnet user-secrets</c> en local et dans le coffre de l'hébergeur ailleurs, jamais dans un appsettings commité.
/// </summary>
internal sealed class ApifyOptions
{
    public const string SectionName = "JobSearch:Apify";

    private const string ActorName = "^[A-Za-z0-9._-]+~[A-Za-z0-9._-]+$";

    public string? Token { get; set; }

    /// <summary>L'outil qui lit les offres rassemblées par Google : les sites d'emploi locaux (« auteur~nom »).</summary>
    [Required]
    [RegularExpression(ActorName)]
    public string GoogleActor { get; set; } = "kaix~google-jobs-scraper";

    [Required]
    [RegularExpression(ActorName)]
    public string LinkedInActor { get; set; } = "valig~linkedin-jobs-scraper";

    /// <summary>L'outil qui cherche sur plus de 60 sites d'emploi du monde, et le seul qui trie vraiment les offres à distance.</summary>
    [Required]
    [RegularExpression(ActorName)]
    public string JobsPipeActor { get; set; } = "jobspipe~jobspipe-job-search";

    /// <summary>
    /// R13 : recherches permises sur 30 jours, tous comptes réunis. Une recherche de 10 offres coûte de 0,01 à 0,03 $, une de 20 le double :
    /// 200 tiennent dans l'offre gratuite d'Apify (5 $ par mois) au Cameroun.
    /// </summary>
    [Range(0, 1_000_000)]
    public int MonthlySearches { get; set; } = 200;

    /// <summary>Durée maximale d'un outil.</summary>
    [Range(10, 300)]
    public int TimeoutSeconds { get; set; } = 60;

    /// <summary>Coût maximal d'un outil par recherche, en dollars.</summary>
    [Range(0.001, 1)]
    public decimal MaxChargeUsd { get; set; } = 0.05m;

    /// <summary>Outils lancés en même temps, toutes recherches réunies : l'offre gratuite d'Apify en refuse plus de 5.</summary>
    [Range(1, 100)]
    public int MaxParallelRuns { get; set; } = 4;
}