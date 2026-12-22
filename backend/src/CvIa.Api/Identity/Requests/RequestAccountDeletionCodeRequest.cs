using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.Identity.Requests;

/// <summary>Demande du code de suppression (UC-010) : il part sur le numéro du compte connecté, dans la langue du compte.</summary>
public sealed record RequestAccountDeletionCodeRequest
{
    /// <summary>Canal d'envoi : <c>sms</c> ou <c>whatsapp</c>.</summary>
    [Required]
    [RegularExpression("^(sms|whatsapp)$")]
    public required string Channel { get; init; }
}