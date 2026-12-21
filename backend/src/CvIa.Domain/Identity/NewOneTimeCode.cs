namespace CvIa.Domain.Identity;

/// <summary>Ce qu'il faut pour créer un code : l'id et l'empreinte du code viennent de l'extérieur, le code en clair jamais.</summary>
public sealed record NewOneTimeCode(
    Guid Id,
    PhoneNumberFingerprint PhoneFingerprint,
    DeviceId Device,
    byte[] CodeHash,
    OneTimeCodeContext Context);