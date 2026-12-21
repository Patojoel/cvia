using System.ComponentModel.DataAnnotations;

namespace CvIa.Infrastructure.Identity.Options;

/// <summary>Section <c>Identity:Consent</c>.</summary>
public sealed class ConsentOptions
{
    public const string SectionName = "Identity:Consent";

    /// <summary>Version des conditions d'utilisation en vigueur (ex. <c>2026-12-20</c>).</summary>
    [Required]
    [StringLength(32, MinimumLength = 1)]
    public string TermsVersion { get; set; } = "";
}