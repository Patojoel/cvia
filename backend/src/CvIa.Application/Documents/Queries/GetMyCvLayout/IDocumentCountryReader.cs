namespace CvIa.Application.Documents.Queries.GetMyCvLayout;

/// <summary>Les réglages de mise en page d'un pays (données de référence, R3).</summary>
public sealed record DocumentCountrySettings(string DefaultFormat, IReadOnlyList<string> Templates);

/// <summary>Le choix mémorisé d'un compte.</summary>
public sealed record CvLayoutRow(string Template, string Format, bool ShowPhoto);

public interface IDocumentCountryReader
{
    Task<DocumentCountrySettings?> Find(string countryCode, CancellationToken cancellationToken);
}

public interface ICvLayoutReader
{
    Task<CvLayoutRow?> Find(Guid userId, CancellationToken cancellationToken);
}