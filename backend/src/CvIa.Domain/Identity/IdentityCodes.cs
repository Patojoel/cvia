namespace CvIa.Domain.Identity;

/// <summary>Les codes publics des énumérations (<c>sms</c>, <c>fr</c>…), ceux de la base et du contrat HTTP.</summary>
public static class IdentityCodes
{
    public static string Code(this OtpChannel channel) => channel == OtpChannel.WhatsApp ? "whatsapp" : "sms";

    public static string Code(this OneTimeCodePurpose purpose) => purpose switch
    {
        OneTimeCodePurpose.AddPhoneNumber => "add_phone_number",
        OneTimeCodePurpose.DeleteAccount => "delete_account",
        _ => "sign_in",
    };

    public static OneTimeCodePurpose ParsePurpose(string code) => code switch
    {
        "add_phone_number" => OneTimeCodePurpose.AddPhoneNumber,
        "delete_account" => OneTimeCodePurpose.DeleteAccount,
        "sign_in" => OneTimeCodePurpose.SignIn,
        _ => throw new ArgumentOutOfRangeException(nameof(code), code, "But de code inconnu."),
    };

    public static string Code(this UiLanguage language) => language == UiLanguage.En ? "en" : "fr";

    public static OtpChannel ParseChannel(string code) => code switch
    {
        "sms" => OtpChannel.Sms,
        "whatsapp" => OtpChannel.WhatsApp,
        _ => throw new ArgumentOutOfRangeException(nameof(code), "Canal inconnu."),
    };

    public static UiLanguage ParseLanguage(string code) => code switch
    {
        "fr" => UiLanguage.Fr,
        "en" => UiLanguage.En,
        _ => throw new ArgumentOutOfRangeException(nameof(code), "Langue inconnue."),
    };
}