using CvIa.Domain.Identity;

namespace CvIa.Application.Identity.Ports;

/// <summary>Le code en clair ne vit que le temps de l'envoi : seule son empreinte est gardée.</summary>
public sealed record OtpMessage(PhoneNumber Phone, OtpChannel Channel, string Code, UiLanguage Language)
{
    public override string ToString() => $"OtpMessage {{ Phone = {Phone}, Channel = {Channel}, Code = [redacted] }}";
}