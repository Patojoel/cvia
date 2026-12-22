namespace CvIa.Infrastructure.Identity.Persistence;

internal sealed class OneTimeCodeRecord
{
    public Guid Id { get; set; }
    public byte[] PhoneFingerprint { get; set; } = [];
    public Guid DeviceId { get; set; }
    public byte[] CodeHash { get; set; } = [];
    public DateTimeOffset SentAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public int Version { get; set; }
    public OneTimeCodeContextRecord? Context { get; set; }
}

internal sealed class OneTimeCodeContextRecord
{
    public Guid OneTimeCodeId { get; set; }
    public string CountryCode { get; set; } = "";
    public string Channel { get; set; } = "";
    public string UiLanguage { get; set; } = "";
    public string TermsVersion { get; set; } = "";

    /// <summary>UC-012 : le compte qui a demandé un code d'ajout de numéro ; <c>null</c> pour un code de connexion.</summary>
    public Guid? RequestedByUserId { get; set; }

    /// <summary>Ce à quoi sert le code : <c>sign_in</c>, <c>add_phone_number</c> ou <c>delete_account</c> (UC-010).</summary>
    public string Purpose { get; set; } = "";
}

internal sealed class OneTimeCodeStateRecord
{
    public Guid Id { get; set; }
    public Guid OneTimeCodeId { get; set; }
    public string Step { get; set; } = "";
    public DateTimeOffset RequestedAt { get; set; }
    public Guid DeviceId { get; set; }
}

internal sealed class OneTimeCodeCompletedStepRecord
{
    public Guid StateId { get; set; }
    public Guid OneTimeCodeId { get; set; }
    public string Step { get; set; } = "";
    public string Outcome { get; set; } = "";
    public DateTimeOffset CompletedAt { get; set; }
}