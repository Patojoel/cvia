using CvIa.Domain.Identity.Errors;

namespace CvIa.Domain.Identity;

/// <summary>Acceptation des conditions et de la politique de données (PRD §7) : version des textes et date.</summary>
public sealed record Consent
{
    private Consent(string termsVersion, DateTimeOffset acceptedAt) => (TermsVersion, AcceptedAt) = (termsVersion, acceptedAt);

    public string TermsVersion { get; }

    public DateTimeOffset AcceptedAt { get; }

    public static Consent Give(string? termsVersion, string currentTermsVersion, DateTimeOffset at) =>
        termsVersion is not null && termsVersion == currentTermsVersion
            ? new Consent(termsVersion, at)
            : throw new TermsNotAccepted();
}