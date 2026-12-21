namespace CvIa.Domain.Identity;

/// <summary>Ce que le code confirmé apprend à l'appelant : le numéro (empreinte) et ce que la demande avait décidé.</summary>
public sealed record CodeConfirmation(PhoneNumberFingerprint PhoneFingerprint, OneTimeCodeContext Context);