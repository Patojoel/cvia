using System.ComponentModel.DataAnnotations;

namespace CvIa.Infrastructure.Identity.Options;

/// <summary>Section <c>Smtp</c> : le serveur qui reçoit les codes (Mailpit en local). Le mot de passe vient des secrets.</summary>
public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";

    [Required]
    public string Host { get; set; } = "";

    [Range(1, 65535)]
    public int Port { get; set; } = 25;

    public bool UseTls { get; set; }

    /// <summary>Expéditeur, au format « Nom &lt;adresse&gt; ».</summary>
    [Required]
    public string From { get; set; } = "";

    public string? Username { get; set; }

    public string? Password { get; set; }
}