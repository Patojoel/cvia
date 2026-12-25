using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.Admin.Requests;

/// <summary>Choisir la version utilisée d'une famille de consignes (UC-084).</summary>
public sealed record ActivatePromptVersionRequest
{
    /// <summary>Une version livrée, ex. <c>cv-assistant/v8</c>.</summary>
    [Required]
    [MaxLength(60)]
    public required string ActiveVersion { get; init; }

    /// <summary>La version lue du choix en cours.</summary>
    [Range(0, int.MaxValue)]
    public required int Version { get; init; }
}