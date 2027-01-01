using System.ComponentModel.DataAnnotations;

using CvIa.Domain.JobCatalog;

namespace CvIa.Api.Admin.Requests;

/// <summary>L'adresse de la liste d'offres d'une source et la façon de la lire.</summary>
public sealed record ChangeJobSourceAccessRequest
{
    /// <summary>La version de la source lue par l'écran.</summary>
    public required int Version { get; init; }

    /// <summary>Adresse publique http ou https, ports 80 et 443 ; <c>null</c> si elle n'est pas connue.</summary>
    [MaxLength(SiteAddress.MaxLength)]
    public required string? ListUrl { get; init; }

    /// <summary>html, api, sitemap, rss, browser, manual ou <c>null</c>.</summary>
    [AllowedValues(
        null, SourceModes.Html, SourceModes.Api, SourceModes.Sitemap, SourceModes.Rss, SourceModes.Browser, SourceModes.Manual)]
    public required string? Mode { get; init; }

    /// <summary>Logiciel de recrutement.</summary>
    [MaxLength(JobSource.MaxPlatformLength)]
    public string? Platform { get; init; }

    /// <summary>Ce qu'un lien d'offre contient.</summary>
    [MaxLength(JobSource.MaxLinkFilterLength)]
    public string? LinkFilter { get; init; }

    /// <summary>Corps envoyé à une API.</summary>
    [MaxLength(JobSource.MaxRequestBodyLength)]
    public string? RequestBody { get; init; }
}

/// <summary>Ce que disent les conditions d'utilisation.</summary>
public sealed record ReviewJobSourceTermsRequest
{
    /// <summary>La version de la source lue par l'écran.</summary>
    public required int Version { get; init; }

    /// <summary>silent, allowed, forbidden ou link_required.</summary>
    [AllowedValues(TermsVerdicts.Silent, TermsVerdicts.Allowed, TermsVerdicts.Forbidden, TermsVerdicts.LinkRequired)]
    public required string Verdict { get; init; }

    /// <summary>Ce qu'il faut retenir.</summary>
    [MaxLength(JobSource.MaxNoteLength)]
    public string? Note { get; init; }

    /// <summary>Qui les a lues.</summary>
    [Required, MaxLength(JobSource.MaxReviewerNameLength)]
    public required string ReviewerName { get; init; }

    /// <summary>Quand (aaaa-mm-jj).</summary>
    public required DateOnly ReviewedOn { get; init; }
}

/// <summary>Écarter une source.</summary>
public sealed record DiscardJobSourceRequest
{
    /// <summary>Pourquoi.</summary>
    [Required, MaxLength(JobSource.MaxReasonLength)]
    public required string Reason { get; init; }
}

/// <summary>Remettre à contrôler une source écartée.</summary>
public sealed record ReopenJobSourceRequest
{
    /// <summary>Ce que le site a écrit, et quand.</summary>
    [Required, MaxLength(JobSource.MaxReasonLength)]
    public required string WrittenAgreement { get; init; }
}

/// <summary>Arrêter une source active.</summary>
public sealed record StopJobSourceRequest
{
    /// <summary>Pourquoi, si on veut le garder.</summary>
    [MaxLength(JobSource.MaxReasonLength)]
    public string? Reason { get; init; }
}
/// <summary>Pourquoi une annonce est retirée.</summary>
public sealed record RemoveCatalogPostingRequest
{
    /// <summary>Le motif, écrit au journal d'administration sans contact.</summary>
    [Required, MaxLength(JobSource.MaxReasonLength)]
    public required string Reason { get; init; }
}