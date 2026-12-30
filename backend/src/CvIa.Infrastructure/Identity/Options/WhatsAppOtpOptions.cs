namespace CvIa.Infrastructure.Identity.Options;

/// <summary>
/// Section <c>Identity:Otp:WhatsApp</c> (UC-111), lue quand <c>Identity:Otp:Sender</c> vaut <c>WhatsApp</c>. <see cref="AccessToken"/>
/// est un secret : <c>dotnet user-secrets</c> ou coffre de l'hébergeur, jamais un fichier commité.
/// </summary>
public sealed class WhatsAppOtpOptions
{
    /// <summary>Identifiant Meta du numéro expéditeur (des chiffres, ce n'est pas le numéro de téléphone).</summary>
    public string PhoneNumberId { get; set; } = "";

    public string AccessToken { get; set; } = "";

    /// <summary>Version de l'API Graph, de la forme <c>v27.0</c>.</summary>
    public string ApiVersion { get; set; } = "";

    /// <summary>Nom du modèle « authentification » approuvé par Meta.</summary>
    public string TemplateName { get; set; } = "";

    public string LanguageFr { get; set; } = "fr";

    public string LanguageEn { get; set; } = "en_US";
}