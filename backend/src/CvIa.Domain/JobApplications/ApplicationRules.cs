using System.Text;
using System.Text.RegularExpressions;

using CvIa.Domain.JobApplications.Errors;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobOffers.Errors;

namespace CvIa.Domain.JobApplications;

/// <summary>Les bornes d'une candidature (UC-090 à UC-092).</summary>
public static partial class ApplicationRules
{
    public const int MaxSubject = 150;
    public const int MaxBody = 4_000;
    public const int MaxNote = 2_000;
    public const int MaxFollowUps = 3;

    /// <summary>UC-090 R7 : e-mails sur les dernières 24 heures, par compte.</summary>
    public const int DailyEmails = 10;

    public static readonly TimeSpan DailyWindow = TimeSpan.FromHours(24);
    public static readonly TimeSpan MinBetweenSends = TimeSpan.FromHours(24);
    public static readonly TimeSpan FollowUpAfter = TimeSpan.FromDays(7);
    public static readonly TimeSpan InterviewWindow = TimeSpan.FromDays(366);

    public static readonly IReadOnlyList<string> StepKinds =
        [ApplicationStages.Waiting, ApplicationStages.Interview, ApplicationStages.Refused, ApplicationStages.Accepted];

    /// <summary>L'étape affichée : la dernière notée, ou « envoyée ».</summary>
    public static string StageOf(string? lastStep) =>
        lastStep is null or ApplicationStages.Waiting ? ApplicationStages.Sent : lastStep;

    /// <summary>UC-092 R1 : 7 jours sans réponse notée, et des relances encore possibles.</summary>
    public static bool IsFollowUpDue(string stage, int sends, DateTimeOffset lastSentAt, DateTimeOffset now) =>
        stage == ApplicationStages.Sent && sends <= MaxFollowUps && now - lastSentAt >= FollowUpAfter;

    /// <summary>UC-090 R7 : refuse le 11e e-mail des dernières 24 heures.</summary>
    public static void CheckDailyLimit(int emailsInWindow)
    {
        if (emailsInWindow >= DailyEmails)
        {
            throw new ApplicationDailyLimit();
        }
    }

    /// <summary>
    /// R5 : un seul destinataire. E-mail : une adresse simple, sans rien qui en ajouterait une autre. WhatsApp : un numéro international, ou
    /// vide (le candidat choisit le contact dans WhatsApp). Leur site : une page web publique, ou vide.
    /// </summary>
    public static string CheckRecipient(ApplicationChannel channel, string recipient)
    {
        var clean = recipient.Trim();
        switch (channel)
        {
            case ApplicationChannel.Email:
                clean = clean.ToLowerInvariant();
                return clean.Length <= 254 && Email().IsMatch(clean) ? clean : throw new ApplicationRecipientInvalid();
            case ApplicationChannel.WhatsApp:
                clean = PhoneSeparators().Replace(clean, "");
                return clean.Length == 0 || Phone().IsMatch(clean) ? clean : throw new ApplicationRecipientInvalid();
            default:
                try
                {
                    return clean.Length == 0 ? "" : JobOfferLinks.Normalize(clean);
                }
                catch (JobOfferLinkInvalid)
                {
                    throw new ApplicationRecipientInvalid();
                }
        }
    }

    /// <summary>Le message nettoyé. Un e-mail a un objet, sur une seule ligne ; les autres canaux n'en ont pas.</summary>
    public static ApplicationMessage CheckMessage(ApplicationChannel channel, string subject, string body)
    {
        var cleanSubject = channel == ApplicationChannel.Email ? Lines(subject).Replace('\n', ' ') : "";
        var cleanBody = Lines(body);
        var valid = cleanSubject.Length <= MaxSubject
            && (channel != ApplicationChannel.Email || cleanSubject.Length > 0)
            && cleanBody.Length is > 0 and <= MaxBody;
        return valid ? new ApplicationMessage(cleanSubject, cleanBody) : throw new ApplicationMessageInvalid();
    }

    /// <summary>Un texte libre sans caractère de contrôle, invisible ni de direction ; deux lignes vides de suite au plus.</summary>
    public static string Lines(string text)
    {
        var clean = new StringBuilder(text.Length);
        foreach (var c in text.Replace("\r\n", "\n", StringComparison.Ordinal))
        {
            if (c == '\n' || !(char.IsControl(c) || IsInvisible(c)))
            {
                clean.Append(c);
            }
        }

        return BlankLines().Replace(clean.ToString(), "\n\n\n").Trim();
    }

    private static bool IsInvisible(char c) => c is (>= '\u200B' and <= '\u200F') or (>= '\u202A' and <= '\u202E')
        or (>= '\u2060' and <= '\u2069') or '\u061C' or '\uFEFF' or '\u00AD';

    [GeneratedRegex(@"\n[ \t]*(\n[ \t]*){3,}")]
    private static partial Regex BlankLines();

    [GeneratedRegex(@"^[a-z0-9._%+'\-]{1,64}@[a-z0-9]([a-z0-9\-]*[a-z0-9])?(\.[a-z0-9]([a-z0-9\-]*[a-z0-9])?)+\z")]
    private static partial Regex Email();

    [GeneratedRegex(@"^\+[1-9][0-9]{7,14}\z")]
    private static partial Regex Phone();

    [GeneratedRegex(@"[\s.\-()]")]
    private static partial Regex PhoneSeparators();
}