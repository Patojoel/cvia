namespace CvIa.Domain.Identity;

/// <summary>La version des conditions d'utilisation en vigueur.</summary>
public sealed record ConsentPolicy(string CurrentTermsVersion);