using System.Globalization;

using CvIa.Domain.JobSearches;

namespace CvIa.Infrastructure.JobSearches.Providers;

/// <summary>Les offres rassemblées par Google : les sites d'emploi du pays, que LinkedIn n'a pas.</summary>
internal static class GoogleJobs
{
    public static object InputOf(JobSearchQuery query, DateOnly today) => new
    {
        Keyword = query.Job,
        Location = Places.Of(query),
        MaxItems = query.Offers,
        IncludeJobDetails = true,
        // Ce filtre écarte les annonces sans date : on ne le met que si le candidat a choisi ses dates.
        Filters = query.HasPeriod && DatePosted(today.DayNumber - query.Since(today).DayNumber) is { } posted ? new { DatePosted = posted } : null,
        Locale = new { query.CountryCode, LanguageCode = query.Language },
    };

    public static FoundPosting ToPosting(Item item) => new(
        item.Title ?? "",
        item.Company ?? "",
        item.Location ?? "",
        item.Description?.Text ?? "",
        new[] { item.ApplyUrl, item.Source?.Url }.Concat((item.ApplyOptions ?? []).Select(option => option?.Url)).OfType<string>().ToList(),
        Dates.Of(item.Dates?.PostedAt),
        Dates.Of(item.Dates?.ValidThrough),
        item.WorkArrangement?.Type == "remote");

    private static string? DatePosted(int days) => days switch
    {
        <= 0 => "past-day",
        <= 2 => "3-days",
        <= 6 => "week",
        <= 29 => "month",
        _ => null,
    };

    internal sealed record Item(
        string? Title,
        string? Company,
        string? Location,
        ItemText? Description,
        ItemDates? Dates,
        ItemSource? Source,
        string? ApplyUrl,
        IReadOnlyList<ItemLink?>? ApplyOptions,
        ItemArrangement? WorkArrangement);

    internal sealed record ItemText(string? Text);

    internal sealed record ItemDates(string? PostedAt, string? ValidThrough);

    internal sealed record ItemSource(string? Url);

    internal sealed record ItemLink(string? Url);

    internal sealed record ItemArrangement(string? Type);
}

/// <summary>LinkedIn : textes complets et dates exactes.</summary>
internal static class LinkedInJobs
{
    public static object InputOf(JobSearchQuery query, DateOnly today) => new
    {
        Keywords = query.Job,
        Location = Places.Of(query),
        DatePosted = DatePosted(today.DayNumber - query.Since(today).DayNumber),
        Limit = query.Offers,
    };

    public static FoundPosting ToPosting(Item item) => new(
        item.Title ?? "",
        item.CompanyName ?? "",
        item.Location ?? "",
        item.Description ?? "",
        // La page de l'annonce d'abord : le lien « postuler » mène souvent à un formulaire sans l'annonce.
        new[] { item.Url, item.ApplyUrl }.OfType<string>().ToList(),
        Dates.Of(item.PostedDate),
        ExpiresOn: null);

    // En secondes ; vide = toutes les dates.
    private static string DatePosted(int days) => days switch
    {
        <= 0 => "r86400",
        <= 6 => "r604800",
        <= 30 => "r2592000",
        _ => "",
    };

    internal sealed record Item(
        string? Title, string? CompanyName, string? Location, string? Description, string? Url, string? ApplyUrl, string? PostedDate);
}

/// <summary>JobsPipe : plus de 60 sites d'emploi (LinkedIn, Indeed, HelloWork, sites d'entreprises…) et un vrai filtre « à distance ».</summary>
internal static class JobsPipe
{
    public static object InputOf(JobSearchQuery query, DateOnly today) => new
    {
        SearchTerms = new[] { query.Job },
        Countries = query.CountryCode.Length > 0 ? new[] { query.CountryCode } : null,
        Locations = query.Town.Length > 0 ? new[] { query.Town } : null,
        PostedAfter = Day(query.Since(today)),
        // Un jour de plus : l'annonce du dernier jour ne doit pas manquer ; le tri du domaine écarte celles d'après.
        PostedBefore = query.To is { } to ? Day(to.AddDays(1)) : null,
        Remote = query.IsRemote ? true : (bool?)null,
        MaxItems = query.Offers,
    };

    public static FoundPosting ToPosting(Item item) => new(
        item.Job_title ?? "",
        item.Company ?? "",
        item.Location ?? "",
        item.Description ?? "",
        new[] { item.Url, item.Source_url, item.Final_url }.OfType<string>().ToList(),
        Dates.Of(item.Date_posted),
        Dates.Of(item.Expires_at),
        item.Remote == true);

    private static string Day(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

#pragma warning disable CA1707 // Les noms de l'outil, tels quels.
    internal sealed record Item(
        string? Job_title, string? Company, string? Location, string? Description, string? Url, string? Source_url, string? Final_url,
        string? Date_posted, string? Expires_at, bool? Remote);
#pragma warning restore CA1707
}

internal static class Places
{
    // Le nom que donne .NET n'est pas toujours celui que comprennent les sites d'emploi ; EH n'en a pas partout.
    private static readonly Dictionary<string, string> Names = new(StringComparer.Ordinal)
    {
        ["CD"] = "Democratic Republic of the Congo",
        ["CG"] = "Republic of the Congo",
        ["EH"] = "Western Sahara",
        ["HK"] = "Hong Kong",
        ["MM"] = "Myanmar",
        ["MO"] = "Macao",
        ["PS"] = "Palestine",
    };

    public static string Of(JobSearchQuery query) =>
        query.Town.Length > 0 ? $"{query.Town}, {CountryOf(query.CountryCode)}" : CountryOf(query.CountryCode);

    public static string CountryOf(string code) => Names.GetValueOrDefault(code) ?? new RegionInfo(code).EnglishName;
}

internal static class Dates
{
    public static DateOnly? Of(string? text) =>
        DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date) ? DateOnly.FromDateTime(date.UtcDateTime) : null;
}