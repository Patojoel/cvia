using CvIa.Application.JobCatalog.Ports;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobCatalog.Errors;
using CvIa.Domain.Shared.Errors;

namespace CvIa.Infrastructure.JobCatalog.Files;

/// <summary>
/// UC-119 R2 : une liste de sources, reconnue par ses premiers octets (classeur Excel ou JSON), lue en mémoire. Rien n'est écrit sur
/// disque et aucune adresse n'est visitée.
/// </summary>
internal sealed class SourceListFile : ISourceListFile
{
    // Au-delà, une cellule n'est plus une adresse ni un réglage : la coupure garde de quoi la voir trop longue.
    internal const int MaxValueLength = 4_097;

    public IReadOnlyList<SourceListRow> Read(byte[] content)
    {
        ArgumentNullException.ThrowIfNull(content);
        try
        {
            if (content.AsSpan().StartsWith("PK\u0003\u0004"u8))
            {
                return XlsxSourceList.Read(content);
            }

            var json = content.AsMemory(content.AsSpan().StartsWith((ReadOnlySpan<byte>)[0xEF, 0xBB, 0xBF]) ? 3 : 0);
            return json.Span.TrimStart(" \t\r\n"u8).StartsWith("{"u8)
                ? JsonSourceList.Read(json)
                : throw new JobSourceListInvalid();
        }
        catch (Exception error) when (error is not DomainError)
        {
            // Fichier abîmé, chiffré ou piégé : refus métier, sans détail technique.
            throw new JobSourceListInvalid();
        }
    }
}