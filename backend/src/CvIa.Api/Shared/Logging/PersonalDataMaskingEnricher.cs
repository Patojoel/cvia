using System.Text.RegularExpressions;

using Serilog.Core;
using Serilog.Events;

namespace CvIa.Api.Shared.Logging;

/// <summary>
/// Masque les données personnelles avant l'écriture d'un log (PRD : logs sans données personnelles).
/// Les secrets et les téléphones se repèrent par le nom de la propriété (même imbriquée), les e-mails et les
/// numéros au format international par leur valeur.
/// </summary>
internal sealed partial class PersonalDataMaskingEnricher : ILogEventEnricher
{
    private const string Hidden = "***";

    // Le nom contient l'un de ces mots : "Otp", "RefreshToken", "ApiSecret"...
    private static readonly string[] SecretWords = ["otp", "password", "token", "secret", "authorization", "cookie"];

    private static readonly string[] PhoneNames = ["to", "recipient", "msisdn"];

    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        foreach (var (name, value) in logEvent.Properties.ToList())
        {
            logEvent.AddOrUpdateProperty(new LogEventProperty(name, MaskValue(name, value)));
        }
    }

    /// <summary>
    /// Masque l'e-mail et le numéro international d'un texte libre, comme un message d'exception, et le jeton d'une page publique dans une
    /// adresse : il ouvre le CV de quelqu'un. L'adresse d'un site de portfolio est un nom de personne.
    /// </summary>
    public static string MaskText(string text) =>
        InternationalPhone().Replace(
            Email().Replace(SiteAddress().Replace(PublicPage().Replace(text, "${path}" + Hidden), "${path}" + Hidden), match => $"{match.Groups["first"].Value}{Hidden}@{match.Groups["domain"].Value}"),
            match => MaskPhone(match.Value));

    private static LogEventPropertyValue MaskValue(string name, LogEventPropertyValue value)
    {
        if (IsSecret(name))
        {
            return new ScalarValue(Hidden);
        }

        return value switch
        {
            ScalarValue { Value: string text } => new ScalarValue(MaskString(name, text)),
            StructureValue structure => new StructureValue(
                structure.Properties.Select(p => new LogEventProperty(p.Name, MaskValue(p.Name, p.Value))),
                structure.TypeTag),
            SequenceValue sequence => new SequenceValue(sequence.Elements.Select(e => MaskValue(name, e))),
            DictionaryValue dictionary => new DictionaryValue(dictionary.Elements.Select(entry =>
                new KeyValuePair<ScalarValue, LogEventPropertyValue>(
                    entry.Key,
                    MaskValue(entry.Key.Value as string ?? name, entry.Value)))),
            _ => value,
        };
    }

    private static string MaskString(string name, string text)
    {
        if (name.Contains("phone", StringComparison.OrdinalIgnoreCase) && !text.Contains('@', StringComparison.Ordinal)
            || PhoneNames.Contains(name, StringComparer.OrdinalIgnoreCase) && !text.Contains('@', StringComparison.Ordinal))
        {
            return MaskPhone(text);
        }

        return MaskText(text);
    }

    // "Code" seul est un secret (code OTP) ; "ErrorCode" et "StatusCode" ne le sont pas. "ApiKey" se termine par "key".
    private static bool IsSecret(string name) =>
        SecretWords.Any(word => name.Contains(word, StringComparison.OrdinalIgnoreCase))
        || name.Equals("code", StringComparison.OrdinalIgnoreCase)
        || name.EndsWith("key", StringComparison.OrdinalIgnoreCase);

    private static string MaskPhone(string text) => text.Length > 2 ? Hidden + text[^2..] : Hidden;

    [GeneratedRegex(@"(?<first>[A-Za-z0-9])[A-Za-z0-9._%+-]*@(?<domain>[A-Za-z0-9.-]+\.[A-Za-z]{2,})")]
    private static partial Regex Email();

    [GeneratedRegex(@"(?<path>/(?:public|p)/)[A-Za-z0-9_-]{22}(?![A-Za-z0-9_-])")]
    private static partial Regex PublicPage();

    [GeneratedRegex(@"(?<path>/(?:public/portfolios|me/portfolio/addresses)/)[^/?#\s""]+")]
    private static partial Regex SiteAddress();

    [GeneratedRegex(@"\+\d{8,15}")]
    private static partial Regex InternationalPhone();
}