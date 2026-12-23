using System.Text.Json;

using CvIa.Domain.JobOffers;

namespace CvIa.Application.JobOffers;

/// <summary>La fiche d'une offre en JSON (colonne jsonb, entrée et sortie de l'IA) : un seul format partout.</summary>
public static class JobOfferSheetJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static string Serialize(JobOfferSheet sheet) => JsonSerializer.Serialize(sheet, Options);

    public static JobOfferSheet Deserialize(string json) =>
        JsonSerializer.Deserialize<JobOfferSheet>(json, Options) ?? throw new JsonException("Fiche d'offre vide.");
}