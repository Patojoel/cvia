using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Ports;

/// <summary>UC-119 R2 : une liste de sites, en Excel ou en JSON. Le contenu est une entrée non fiable.</summary>
public interface ISourceListFile
{
    /// <summary>Lève <c>JobSourceListInvalid</c> si le fichier n'est pas une liste lisible ou dépasse les bornes.</summary>
    IReadOnlyList<SourceListRow> Read(byte[] content);
}