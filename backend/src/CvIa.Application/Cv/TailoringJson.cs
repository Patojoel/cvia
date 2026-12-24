using System.Text.Json;

using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv;

/// <summary>Le format JSON des colonnes <c>jsonb</c> de UC-068 et UC-069 : les demandes d'une offre et les changements d'un CV adapté.</summary>
public static class TailoringJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static string Serialize(IReadOnlyList<OfferDemand> demands) => JsonSerializer.Serialize(demands, Options);

    public static string Serialize(IReadOnlyList<TailoringChange> changes) => JsonSerializer.Serialize(changes, Options);

    public static IReadOnlyList<OfferDemand> Demands(string json) => Read<OfferDemand>(json);

    public static IReadOnlyList<TailoringChange> Changes(string json) => Read<TailoringChange>(json);

    private static List<T> Read<T>(string json) => JsonSerializer.Deserialize<List<T>>(json, Options) ?? throw new CvDocumentInvalid();
}