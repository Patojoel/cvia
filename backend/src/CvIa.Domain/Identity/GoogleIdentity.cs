namespace CvIa.Domain.Identity;

/// <summary>Ce que Google atteste après l'échange du code : l'identifiant stable (<c>sub</c>), l'e-mail et sa vérification.</summary>
public sealed record GoogleIdentity(string GoogleId, string Email, bool EmailIsVerified)
{
    /// <summary>L'e-mail en minuscules et sans espaces : c'est lui que la base rend unique.</summary>
    public string NormalizedEmail => Email.Trim().ToLowerInvariant();
}