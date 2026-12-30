using System.Text.Json;

using CvIa.Domain.Cv;
using CvIa.Domain.JobOffers;

namespace CvIa.Application.JobOffers;

/// <summary>La fiche d'une offre en JSON (colonne jsonb, entrée et sortie de l'IA) : un seul format partout.</summary>
public static class JobOfferSheetJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    // Hors du contrat de la fiche (JsonIgnore) : seule la colonne jsonb la garde, et seulement si elle n'est pas vide.
    private const string AskedSites = "askedSites";

    public static string Serialize(JobOfferSheet sheet)
    {
        var json = JsonSerializer.SerializeToNode(sheet, Options)!.AsObject();
        if (sheet.AskedSites.Count > 0)
        {
            json[AskedSites] = JsonSerializer.SerializeToNode(sheet.AskedSites, Options);
        }

        return json.ToJsonString(Options);
    }

    /// <summary>Une valeur gardée qui n'est pas un site connu est ignorée.</summary>
    public static JobOfferSheet Deserialize(string json)
    {
        var sheet = JsonSerializer.Deserialize<JobOfferSheet>(json, Options) ?? throw new JsonException("Fiche d'offre vide.");
        using var document = JsonDocument.Parse(json);
        return document.RootElement.TryGetProperty(AskedSites, out var sites) && sites.ValueKind == JsonValueKind.Array
            ? sheet with
            {
                AskedSites = CvLinkSites.Only(sites.EnumerateArray()
                    .Where(site => site.ValueKind == JsonValueKind.String)
                    .Select(site => site.GetString()!)),
            }
            : sheet;
    }
}