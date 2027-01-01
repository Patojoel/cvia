namespace CvIa.Application.JobCatalog.Ports;

/// <summary>Ce qu'un lecteur doit savoir de la liste d'une source.</summary>
public sealed record SourceListRequest(string ListUrl, string? Platform, string? LinkFilter, string? RequestBody);

/// <summary>
/// Les liens d'annonces d'une liste. <c>Failure</c> : pourquoi elle n'a pas été lue (un code), sinon <c>null</c>.
/// <c>SuggestedLinkFilter</c> : le filtre proposé quand la source n'en a pas.
/// </summary>
public sealed record SourceListing(
    IReadOnlyList<string> Links,
    string? Failure = null,
    string? SuggestedLinkFilter = null,
    IReadOnlyDictionary<string, ListMark>? Marks = null);

/// <summary>Ce que la liste dit d'un lien (titre, date) : changé, la page est relue la nuit (UC-120 R4).</summary>
public sealed record ListMark(string Text, DateOnly? ListedOn);

/// <summary>Lit la liste d'une source, un lecteur par mode. Il respecte robots.txt et le délai du site.</summary>
public interface ISourceListReader
{
    string Mode { get; }

    Task<SourceListing> Read(SourceListRequest request, CancellationToken cancellationToken);
}