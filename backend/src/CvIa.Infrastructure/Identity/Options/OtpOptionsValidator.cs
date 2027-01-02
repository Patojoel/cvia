using System.Text.RegularExpressions;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Identity.Options;

/// <summary>
/// Le fournisseur Smtp (Mailpit) n'atteint aucun téléphone : hors Development et Test, l'API ne démarre qu'avec WhatsApp réglé, ou avec
/// l'envoi fermé exprès (UC-111 R6 et R9).
/// </summary>
internal sealed partial class OtpOptionsValidator(IHostEnvironment environment) : IValidateOptions<OtpOptions>
{
    public ValidateOptionsResult Validate(string? name, OtpOptions options)
    {
        var error = options.Sender switch
        {
            OtpOptions.WhatsAppSender when options.DailyBudgetPerCountry is null =>
                "Identity:Otp:DailyBudgetPerCountry est obligatoire avec WhatsApp : à régler sous le quota accordé par Meta.",
            OtpOptions.WhatsAppSender => WhatsAppError(options.WhatsApp),
            OtpOptions.ClosedSender => null,
            OtpOptions.SmtpSender when environment.IsDevelopment() || environment.IsEnvironment("Test") => null,
            OtpOptions.SmtpSender => $"Identity:Otp:Sender = Smtp n'est accepté qu'en Development et Test : ailleurs, choisir {OtpOptions.WhatsAppSender} ou {OtpOptions.ClosedSender}.",
            _ => $"Identity:Otp:Sender doit valoir '{OtpOptions.WhatsAppSender}', '{OtpOptions.ClosedSender}' ou '{OtpOptions.SmtpSender}'.",
        };
        if (error is not null)
        {
            return ValidateOptionsResult.Fail(error);
        }

        // Le blocage se calcule depuis le dernier rejet : un code qui vit plus longtemps que le blocage le contournerait.
        if (options.CodeLifetimeSeconds >= options.LockoutMinutes * 60)
        {
            return ValidateOptionsResult.Fail("Identity:Otp:LockoutMinutes doit durer plus longtemps que CodeLifetimeSeconds.");
        }

        return options.MaxCodesPerNumberAndDevice > options.MaxCodesPerNumber
            ? ValidateOptionsResult.Fail("Identity:Otp:MaxCodesPerNumberAndDevice ne peut pas dépasser MaxCodesPerNumber.")
            : ValidateOptionsResult.Success;
    }

    /// <summary>Aucun message ne cite la valeur refusée : elle peut être le jeton.</summary>
    private static string? WhatsAppError(WhatsAppOtpOptions settings)
    {
        const string section = "Identity:Otp:WhatsApp:";
        if (!PhoneNumberIdFormat().IsMatch(settings.PhoneNumberId))
        {
            return section + "PhoneNumberId est requis, en chiffres seulement.";
        }

        // ASCII visible seulement : ni espace, ni saut de ligne collé avec le jeton, ni caractère qu'un en-tête refuse.
        if (settings.AccessToken.Length == 0 || settings.AccessToken.Any(c => c is < '!' or > '~'))
        {
            return section + "AccessToken est requis, sans espace ni saut de ligne.";
        }

        if (!ApiVersionFormat().IsMatch(settings.ApiVersion))
        {
            return section + "ApiVersion est requis, de la forme v27.0.";
        }

        if (string.IsNullOrWhiteSpace(settings.TemplateName))
        {
            return section + "TemplateName est requis.";
        }

        if (string.IsNullOrWhiteSpace(settings.LanguageFr))
        {
            return section + "LanguageFr est requis.";
        }

        return string.IsNullOrWhiteSpace(settings.LanguageEn) ? section + "LanguageEn est requis." : null;
    }

    [GeneratedRegex(@"^[0-9]{1,32}\z")]
    private static partial Regex PhoneNumberIdFormat();

    [GeneratedRegex(@"^v[0-9]{1,3}\.[0-9]{1,3}\z")]
    private static partial Regex ApiVersionFormat();
}