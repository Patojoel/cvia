using CvIa.Domain.JobCatalog.Errors;

namespace CvIa.Domain.JobCatalog;

/// <summary>Une ligne d'une liste importée, telle que le fichier l'écrit : rien n'y est encore nettoyé ni vérifié.</summary>
public sealed record SourceListRow(
    string? Name = null,
    string? Category = null,
    string? SiteUrl = null,
    string? ListUrl = null,
    string? Mode = null,
    string? Platform = null,
    string? LinkFilter = null,
    string? RequestBody = null,
    string? CountryCode = null,
    string? CountryName = null);

/// <summary>UC-119 R2 : les limites d'une liste de sources.</summary>
public static class JobSourceList
{
    public const int MaxFileBytes = 5 * 1024 * 1024;

    public const int MaxRows = 1_000;

    public static void ThrowIfTooLarge(long bytes)
    {
        if (bytes > MaxFileBytes)
        {
            throw new JobSourceListTooLarge();
        }
    }
}