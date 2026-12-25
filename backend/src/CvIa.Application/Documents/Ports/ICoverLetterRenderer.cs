namespace CvIa.Application.Documents.Ports;

/// <summary>
/// Une lettre prête à mettre en page : l'expéditeur (nom et coordonnées du CV adapté), le destinataire (entreprise et lieu de l'offre),
/// le lieu et la date, l'objet et le texte.
/// </summary>
public sealed record CoverLetterRendering(
    string FullName, IReadOnlyList<string> Contact, IReadOnlyList<string> Recipient, string DateLine, string Subject, string Body);

/// <summary>UC-062 R6 : met une lettre en page. Le texte du candidat est écrit tel quel, jamais interprété.</summary>
public interface ICoverLetterRenderer
{
    Task<byte[]> Pdf(CoverLetterRendering rendering, CancellationToken cancellationToken);

    Task<byte[]> Word(CoverLetterRendering rendering, CancellationToken cancellationToken);
}