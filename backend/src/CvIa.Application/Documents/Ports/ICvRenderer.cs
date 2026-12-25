using CvIa.Domain.Cv;
using CvIa.Domain.Documents;

namespace CvIa.Application.Documents.Ports;

/// <summary>
/// Ce qu'il faut pour mettre un CV en page : le CV tel que le format le montre, la photo à afficher, le modèle, la langue des titres et
/// l'apparence choisie (UC-048).
/// </summary>
public sealed record CvRendering(CvPrintable Printable, CvImage? Photo, string Template, string Language, CvStyleSettings Style);

/// <summary>Met un CV en page (UC-041 à UC-043). Le texte du candidat est écrit tel quel, jamais interprété.</summary>
public interface ICvRenderer
{
    /// <summary>UC-042 : un PDF au texte sélectionnable, de moins de 500 Ko.</summary>
    Task<byte[]> Pdf(CvRendering rendering, CancellationToken cancellationToken);

    /// <summary>UC-041 : l'aperçu de la première page, en PNG.</summary>
    Task<byte[]> Preview(CvRendering rendering, CancellationToken cancellationToken);

    /// <summary>UC-043 : un Word (.docx) simple et modifiable, sans photo.</summary>
    Task<byte[]> Word(CvRendering rendering, CancellationToken cancellationToken);
}