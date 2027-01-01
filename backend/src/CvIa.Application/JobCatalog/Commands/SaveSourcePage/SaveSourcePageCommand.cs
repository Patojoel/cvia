using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Commands.SaveSourcePage;

/// <summary>
/// Ce qu'une page a donné cette nuit, avec son annonce si elle est gardée. <c>Outcome</c> vide : le texte n'a pas changé, la dernière
/// réponse reste.
/// </summary>
public sealed record SaveSourcePageCommand(
    Guid ReadingId,
    Guid PageId,
    DateOnly Night,
    string ListHash,
    string? ContentHash,
    string? Outcome,
    string? Reason = null,
    CatalogPosting? Posting = null)
    : ICommand<SaveSourcePageResponse>;