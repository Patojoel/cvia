namespace CvIa.Domain.Identity;

/// <summary>L'inscription : version des conditions acceptées, date, code de parrainage facultatif.</summary>
public sealed record UserRegistration(string TermsVersion, DateTimeOffset TermsAcceptedAt, string? ReferralCode);