using System.Globalization;
using System.Text;

namespace CvIa.Domain.Cv;

/// <summary>UC-093 : ce qu'on demande à l'assistant pour un métier, et ce qu'on garde de sa réponse.</summary>
public static class JobChoicesRules
{
    public const int MaxTitle = 60;
    public const int MaxTasks = 8;
    public const int MaxSkills = 10;
    public const int MaxDegrees = 6;

    /// <summary>En dessous, ce n'était pas un métier (R8) : rien n'est proposé ni gardé.</summary>
    private const int MinTasks = 3;
    private const int MinTitle = 2;
    private const int TaskLength = 80;
    private const int SkillLength = 40;
    private const int DegreeLength = 80;

    /// <summary>Au-delà, une ligne est redemandée et effacée : une mauvaise réponse, ou un nom écrit par mégarde, ne reste pas (R5, R6).</summary>
    public static readonly TimeSpan KeptFor = TimeSpan.FromDays(90);

    /// <summary>« Web3 », « 3x8 » passent ; un numéro de téléphone, non.</summary>
    private const int MaxDigits = 3;

    /// <summary>
    /// Le métier à chercher, ou <c>null</c> s'il est trop court, trop long, ou contient un numéro ou une adresse (R6 : rien sur la personne ne
    /// part à l'assistant). La clé est ce que l'assistant lit, à la casse près : avec ses espaces et ses accents, sinon « The rapist » rangerait
    /// sa réponse sous « Therapist ».
    /// </summary>
    public static JobChoicesSubject? SubjectOf(string countryCode, string language, string title)
    {
        ArgumentNullException.ThrowIfNull(title);
        var raw = string.Concat(title.Normalize(NormalizationForm.FormC).Where(c => char.GetUnicodeCategory(c) != UnicodeCategory.Format));
        if (TailoringGuard.HasAddress(raw) || raw.Count(char.IsDigit) > MaxDigits)
        {
            return null;
        }

        var clean = string.Join(' ', string.Concat(raw.Select(c => IsAllowed(c) ? c : ' ')).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return clean.Length is < MinTitle or > MaxTitle || !clean.Any(char.IsLetter)
            ? null
            : new JobChoicesSubject(countryCode, language, clean, clean.ToLowerInvariant());
    }

    /// <summary>
    /// R1, R4 : des lignes courtes, sans doublon, sans chiffre, sans adresse, et sans faute du modèle (accents perdus). Elles s'écrivent telles quelles sur le CV de qui les touche,
    /// et servent à tous.
    /// </summary>
    public static JobChoices Keep(JobChoices proposed)
    {
        ArgumentNullException.ThrowIfNull(proposed);
        var tasks = Lines(proposed.Tasks, TaskLength, MaxTasks);
        return tasks.Count < MinTasks
            ? JobChoices.None
            : new JobChoices(tasks, Lines(proposed.Skills, SkillLength, MaxSkills), Lines(proposed.Degrees, DegreeLength, MaxDegrees));
    }

    // Ce qui s'écrit sur un CV : ni chiffre, ni balise, ni caractère invisible ou qui inverse le sens du texte.
    private static bool IsPrintable(char c) => char.IsLetter(c) || c is ' ' or '\'' or '’' or '-' or '/' or '+' or '#' or '&' or '.' or ',' or '(' or ')';

    private static bool IsAllowed(char c) => char.IsLetterOrDigit(c) || c is '\'' or '’' or '-' or '/' or '+' or '#' or '&' or '.';

    private static List<string> Lines(IReadOnlyList<string> texts, int length, int max)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        return texts
            .Select(text => string.Join(' ', (text ?? "").Normalize(NormalizationForm.FormC).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).Trim('-', '•', '*', ' ', '.', ';'))
            .Where(text => text.Length > 1 && text.Length <= length && !TailoringGuard.HasAddress(text)
                && !DamagedText.In(text) && text.All(IsPrintable)
                && seen.Add(TailoredCvRules.Normalize(text)))
            .Select(text => char.ToUpperInvariant(text[0]) + text[1..])
            .Take(max)
            .ToList();
    }
}