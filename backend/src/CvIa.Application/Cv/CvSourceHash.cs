using System.Security.Cryptography;
using System.Text.Json;

using CvIa.Domain.Cv;
using CvIa.Domain.JobOffers;

namespace CvIa.Application.Cv;

/// <summary>L'empreinte de ce qui a été noté : différente de celle du moment, le score est à refaire.</summary>
public static class CvSourceHash
{
    /// <summary>UC-094 R1 : ce qui compte pour la grille d'une offre. L'entreprise, le lieu ou le contact corrigés ne la changent pas.</summary>
    public static string OfGrid(JobOfferSheet sheet) =>
        Hash(JsonSerializer.SerializeToUtf8Bytes(new { sheet.Title, sheet.Missions, sheet.Skills, sheet.Education, sheet.Experience }));

    /// <summary>UC-068 R10 : la fiche de l'offre et le CV global comparés.</summary>
    public static string OfComparison(JobOfferSheet sheet, CvDocument cv) =>
        Hash([.. JsonSerializer.SerializeToUtf8Bytes(sheet), .. Content(cv)]);

    /// <summary>UC-094 : la grille de l'offre et le CV adapté.</summary>
    public static string OfTailoredCv(JobOfferSheet sheet, CvDocument cv) => Hash([.. Convert.FromHexString(OfGrid(sheet)), .. Content(cv)]);

    /// <summary>UC-095 : le CV global.</summary>
    public static string OfGlobalCv(CvDocument cv) => Hash(Content(cv));

    /// <summary>UC-108 : un lien ne change aucun score.</summary>
    private static byte[] Content(CvDocument cv) => CvDocumentJson.SerializeToUtf8(cv with { Links = [] });

    private static string Hash(byte[] content) => Convert.ToHexString(SHA256.HashData(content));
}