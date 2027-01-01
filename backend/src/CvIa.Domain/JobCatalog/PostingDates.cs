using System.Globalization;
using System.Text.RegularExpressions;

namespace CvIa.Domain.JobCatalog;

/// <summary>UC-120 R5 : une date calculée par le code depuis l'extrait de la page. Au moindre doute, elle reste vide.</summary>
public static partial class PostingDates
{
    private static readonly string[] Months =
    [
        "janvier|january|jan", "fevrier|february|feb", "mars|march|mar", "avril|april|apr", "mai|may", "juin|june|jun",
        "juillet|july|jul", "aout|august|aug", "septembre|september|sept|sep", "octobre|october|oct", "novembre|november|nov",
        "decembre|december|dec",
    ];

    /// <summary>Le texte écrit-il au moins une date ? Sans IA, avant de la payer (UC-120 R12).</summary>
    public static bool Appears(string text, DateOnly today) => Read(text, today, language: null) is not null;

    public static DateOnly? Read(string? extract, DateOnly today, string? language)
    {
        var text = PostingText.Plain(extract);
        if (Iso().Match(text) is { Success: true } iso)
        {
            return Day(Number(iso, "y"), Number(iso, "m"), Number(iso, "d"));
        }

        if (Numeric().Match(text) is { Success: true } numeric)
        {
            var (first, second) = (Number(numeric, "a"), Number(numeric, "b"));
            // « 03/04/2027 » en anglais peut être le 3 avril ou le 4 mars.
            if (language == "en" && first <= 12 && second <= 12 && first != second)
            {
                return null;
            }

            var isMonthFirst = language == "en" && second > 12;
            return Day(Number(numeric, "y"), isMonthFirst ? first : second, isMonthFirst ? second : first);
        }

        foreach (var pattern in new[] { DayMonth(), MonthDay() })
        {
            if (pattern.Match(text) is { Success: true } written && MonthOf(written.Groups["m"].Value) is { } month)
            {
                return Day(Number(written, "y"), month, Number(written, "d"));
            }
        }

        return Relative(text, today);
    }

    private static DateOnly? Relative(string text, DateOnly today)
    {
        if (Today().IsMatch(text))
        {
            return today;
        }

        if (Yesterday().IsMatch(text))
        {
            return today.AddDays(-1);
        }

        var ago = Ago().Match(text);
        if (!ago.Success)
        {
            return null;
        }

        var count = ago.Groups["n"].Value is var n && int.TryParse(n, CultureInfo.InvariantCulture, out var number) ? number : 1;
        var unit = ago.Groups["u"].Value;
        return count > 366 ? null
            : unit is "jour" or "day" ? today.AddDays(-count)
            : unit is "semaine" or "week" ? today.AddDays(-7 * count)
            : unit is "mois" or "month" ? today.AddMonths(-count)
            : today;
    }

    private static int Number(Match match, string group) => int.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);

    private static int? MonthOf(string word)
    {
        var index = Array.FindIndex(Months, names => names.Split('|').Contains(word));
        return index < 0 ? null : index + 1;
    }

    private static DateOnly? Day(int year, int month, int day) =>
        year is >= 2000 and <= 2100 && month is >= 1 and <= 12 && day >= 1 && day <= DateTime.DaysInMonth(year, month)
            ? new DateOnly(year, month, day)
            : null;

    [GeneratedRegex(@"\b(?<y>\d{4})-(?<m>\d{2})-(?<d>\d{2})", RegexOptions.None, matchTimeoutMilliseconds: 2000)]
    private static partial Regex Iso();

    [GeneratedRegex(@"\b(?<a>\d{1,2})[/.\-](?<b>\d{1,2})[/.\-](?<y>\d{4})\b", RegexOptions.None, matchTimeoutMilliseconds: 2000)]
    private static partial Regex Numeric();

    [GeneratedRegex(@"\b(?<d>\d{1,2})(?:er|st|nd|rd|th)? (?<m>[a-z]+)\.? (?<y>\d{4})\b", RegexOptions.None, matchTimeoutMilliseconds: 2000)]
    private static partial Regex DayMonth();

    [GeneratedRegex(@"\b(?<m>[a-z]+)\.? (?<d>\d{1,2})(?:st|nd|rd|th)?,? (?<y>\d{4})\b", RegexOptions.None, matchTimeoutMilliseconds: 2000)]
    private static partial Regex MonthDay();

    [GeneratedRegex(@"\b(aujourd'hui|today|just posted|a l'instant)\b", RegexOptions.None, matchTimeoutMilliseconds: 2000)]
    private static partial Regex Today();

    [GeneratedRegex(@"\b(hier|yesterday)\b", RegexOptions.None, matchTimeoutMilliseconds: 2000)]
    private static partial Regex Yesterday();

    // « 30+ days ago » ne dit pas quand : le « + » empêche la lecture.
    [GeneratedRegex(
        @"(?:\bil y a (?<n>\d{1,4}|une?) (?<u>jour|semaine|mois|heure|minute)s?\b)|(?:(?<![\d+])\b(?<n>\d{1,4}|an?|one) (?<u>day|week|month|hour|minute)s? ago\b)",
        RegexOptions.None, matchTimeoutMilliseconds: 2000)]
    private static partial Regex Ago();
}