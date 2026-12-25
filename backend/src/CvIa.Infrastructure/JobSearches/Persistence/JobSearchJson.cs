using System.Text.Json;

namespace CvIa.Infrastructure.JobSearches.Persistence;

/// <summary>La demande et les annonces en jsonb : un seul format partout.</summary>
internal static class JobSearchJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Options);

    public static T Deserialize<T>(string json) => JsonSerializer.Deserialize<T>(json, Options) ?? throw new JsonException("Recherche d'offres vide.");
}