namespace CvIa.Domain.JobCatalog;

/// <summary>Comment la liste d'offres d'une source se lit. <c>browser</c> et <c>manual</c> ne s'activent pas.</summary>
public static class SourceModes
{
    public const string Html = "html";
    public const string Api = "api";
    public const string Sitemap = "sitemap";
    public const string Rss = "rss";
    public const string Browser = "browser";
    public const string Manual = "manual";

    public static readonly IReadOnlyList<string> All = [Html, Api, Sitemap, Rss, Browser, Manual];
}