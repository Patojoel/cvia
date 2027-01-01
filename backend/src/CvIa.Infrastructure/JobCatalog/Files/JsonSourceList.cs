using System.Text.Json;

using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobCatalog.Errors;

namespace CvIa.Infrastructure.JobCatalog.Files;

/// <summary>Une liste <c>{ sources: [...] }</c>. Ce qu'elle dit de la vérification et de robots.txt n'est pas repris (UC-119 R5, R6).</summary>
internal static class JsonSourceList
{
    private static readonly JsonDocumentOptions Options = new() { MaxDepth = 16, AllowDuplicateProperties = false };

    public static IReadOnlyList<SourceListRow> Read(ReadOnlyMemory<byte> content)
    {
        using var document = JsonDocument.Parse(content, Options);
        var sources = document.RootElement.GetProperty("sources");
        return sources.GetArrayLength() <= JobSourceList.MaxRows
            ? [.. sources.EnumerateArray().Select(Row)]
            : throw new JobSourceListInvalid();
    }

    private static SourceListRow Row(JsonElement source)
    {
        var collect = source.TryGetProperty("collecte", out var found) && found.ValueKind == JsonValueKind.Object ? found : default;
        return new SourceListRow(
            Text(source, "nom"),
            Text(source, "categorie"),
            Text(source, "url_officielle"),
            Text(collect, "url") ?? Text(source, "url_recrutement"),
            ModeOf(collect),
            Text(collect, "plateforme")?.ToLowerInvariant(),
            Text(collect, "filtre_url_offre"),
            Raw(collect, "corps_requete"),
            Text(source, "pays_code"));
    }

    private static string? ModeOf(JsonElement collect)
    {
        if (collect.ValueKind == JsonValueKind.Object
            && collect.TryGetProperty("rendu_javascript", out var scripted) && scripted.ValueKind == JsonValueKind.True)
        {
            return SourceModes.Browser;
        }

        return Text(collect, "methode") switch
        {
            "HTML" => SourceModes.Html,
            "API" => SourceModes.Api,
            "SITEMAP" => SourceModes.Sitemap,
            "RSS" => SourceModes.Rss,
            "MANUEL" => SourceModes.Manual,
            _ => null,
        };
    }

    private static string? Text(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? Clip(value.GetString()!)
            : null;

    private static string? Raw(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Object
            ? Clip(JsonSerializer.Serialize(value))
            : null;

    private static string Clip(string text) =>
        text.Length <= SourceListFile.MaxValueLength ? text : text[..SourceListFile.MaxValueLength];
}