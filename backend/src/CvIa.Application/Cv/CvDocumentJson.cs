using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

using CvIa.Domain.Cv;

namespace CvIa.Application.Cv;

/// <summary>
/// Le format JSON d'un document de CV (colonne <c>jsonb</c>, entrée d'une tâche) : camelCase, propriété inconnue refusée. Un JSON illisible
/// devient <see cref="Domain.Cv.Errors.CvDocumentInvalid"/>.
/// </summary>
public static class CvDocumentJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        NumberHandling = JsonNumberHandling.Strict,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { SkipEmptyLinks } },
    };

    /// <summary>
    /// UC-108 : une liste de liens vide ne s'écrit pas. Un CV sans lien garde son écriture d'avant, donc l'empreinte de ses scores, et les
    /// demandes à l'IA ne mentionnent pas la rubrique.
    /// </summary>
    private static void SkipEmptyLinks(JsonTypeInfo type)
    {
        if (type.Type == typeof(CvDocument))
        {
            type.Properties.Single(property => property.Name == "links").ShouldSerialize = (_, links) => links is IReadOnlyList<CvLink> { Count: > 0 };
        }
    }

    public static string Serialize(CvDocument document) => JsonSerializer.Serialize(document, Options);

    public static byte[] SerializeToUtf8(CvDocument document) => JsonSerializer.SerializeToUtf8Bytes(document, Options);

    public static CvDocument Deserialize(string json) => Parse(() => JsonSerializer.Deserialize<CvDocument>(json, Options));

    public static CvDocument Deserialize(byte[] utf8) => Parse(() => JsonSerializer.Deserialize<CvDocument>(utf8, Options));

    /// <summary>UC-047 : plusieurs documents (les propositions d'une amélioration), en un tableau JSON.</summary>
    public static string SerializeMany(IReadOnlyList<CvDocument> documents) => JsonSerializer.Serialize(documents, Options);

    public static IReadOnlyList<CvDocument> DeserializeMany(string json)
    {
        try
        {
            var documents = JsonSerializer.Deserialize<List<CvDocument>>(json, Options) ?? throw new Domain.Cv.Errors.CvDocumentInvalid();
            return documents.Select(CvDocumentRules.Validate).ToList();
        }
        catch (JsonException)
        {
            throw new Domain.Cv.Errors.CvDocumentInvalid();
        }
    }

    private static CvDocument Parse(Func<CvDocument?> read)
    {
        try
        {
            return CvDocumentRules.Validate(read() ?? throw new Domain.Cv.Errors.CvDocumentInvalid());
        }
        catch (JsonException)
        {
            throw new Domain.Cv.Errors.CvDocumentInvalid();
        }
    }
}