using CvIa.Domain.Identity;

namespace CvIa.Application.Identity.Ports;

/// <summary>
/// Le code en clair ne vit que le temps de l'envoi : seule son empreinte est gardée. <paramref name="Purpose"/> choisit le texte :
/// un code de suppression le dit (UC-010), pour qu'une demande que le titulaire n'a pas faite se remarque.
/// </summary>
public sealed record OtpMessage(
    PhoneNumber Phone, OtpChannel Channel, string Code, UiLanguage Language, OneTimeCodePurpose Purpose = OneTimeCodePurpose.SignIn)
{
    public override string ToString() => $"OtpMessage {{ Phone = {Phone}, Channel = {Channel}, Code = [redacted] }}";
}