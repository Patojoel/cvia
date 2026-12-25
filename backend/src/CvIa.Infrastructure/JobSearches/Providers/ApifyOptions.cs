using System.ComponentModel.DataAnnotations;

namespace CvIa.Infrastructure.JobSearches.Providers;

/// <summary>
/// Section <c>JobSearch:Apify</c> (UC-096). Sans <see cref="Token"/>, la recherche d'offres est cachée. Le jeton vit dans
/// <c>dotnet user-secrets</c> en local et dans le coffre de l'hébergeur ailleurs, jamais dans un appsettings commité.
/// </summary>
internal sealed class ApifyOptions
{
    public const string SectionName = "JobSearch:Apify";

    public string? Token { get; set; }

    /// <summary>L'outil Apify qui lit les offres rassemblées par Google (« auteur~nom »).</summary>
    [Required]
    [RegularExpression("^[A-Za-z0-9._-]+~[A-Za-z0-9._-]+$")]
    public string Actor { get; set; } = "kaix~google-jobs-scraper";

    /// <summary>R13 : recherches permises sur 30 jours, tous comptes réunis (environ 0,005 $ chacune).</summary>
    [Range(0, 1_000_000)]
    public int MonthlySearches { get; set; } = 800;

    /// <summary>Durée maximale d'une recherche.</summary>
    [Range(10, 300)]
    public int TimeoutSeconds { get; set; } = 60;

    /// <summary>Coût maximal d'une recherche, en dollars.</summary>
    [Range(0.001, 1)]
    public decimal MaxChargeUsd { get; set; } = 0.02m;
}