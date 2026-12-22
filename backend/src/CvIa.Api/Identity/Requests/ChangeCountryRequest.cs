using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.Identity.Requests;

/// <summary>Le nouveau pays du compte connecté (UC-007b).</summary>
public sealed record ChangeCountryRequest
{
    /// <summary>Code ISO 3166-1 alpha-2, en majuscules (ex. CM). Le pays doit être ouvert.</summary>
    [Required]
    [RegularExpression("^[A-Z]{2}$")]
    public required string CountryCode { get; init; }
}