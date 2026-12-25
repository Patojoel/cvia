using System.Text.Json;

using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv;

/// <summary>Le format JSON des colonnes <c>jsonb</c> de UC-068 et UC-069 : les scores et les changements d'un CV adapté.</summary>
public static class TailoringJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    /// <summary>UC-094, UC-095 : une grille, un score ou une note, tels que le domaine les garde.</summary>
    public static string SerializeScore<T>(T score) => JsonSerializer.Serialize(score, Options);

    public static T Score<T>(string json) => JsonSerializer.Deserialize<T>(json, Options) ?? throw new CvDocumentInvalid();

    public static string Serialize(IReadOnlyList<TailoringChange> changes) => JsonSerializer.Serialize(changes, Options);

    public static IReadOnlyList<TailoringChange> Changes(string json) => Score<List<TailoringChange>>(json);
}