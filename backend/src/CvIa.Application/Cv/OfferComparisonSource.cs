using System.Security.Cryptography;
using System.Text.Json;

using CvIa.Domain.Cv;
using CvIa.Domain.JobOffers;

namespace CvIa.Application.Cv;

/// <summary>UC-068 R10 : l'empreinte de ce qui a été comparé (la fiche de l'offre et le CV global).</summary>
public static class OfferComparisonSource
{
    public static string HashOf(JobOfferSheet sheet, CvDocument cv) => Convert.ToHexString(SHA256.HashData(
        [.. JsonSerializer.SerializeToUtf8Bytes(sheet), .. CvDocumentJson.SerializeToUtf8(cv)]));
}