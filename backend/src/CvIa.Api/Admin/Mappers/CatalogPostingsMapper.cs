using CvIa.Api.Admin.Requests;
using CvIa.Application.JobCatalog.Commands.RemoveCatalogPosting;
using CvIa.Application.JobCatalog.Queries.SearchCatalogPostings;
using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CvIa.Api.Admin.Mappers;

internal static class CatalogPostingsMapper
{
    private const int MinText = 3;
    private const int MaxText = 200;

    /// <returns><c>null</c> si le pays ou le texte, nettoyé, ne convient pas.</returns>
    public static SearchCatalogPostingsQuery? ToQuery(string countryCode, string text) =>
        countryCode is [>= 'A' and <= 'Z', >= 'A' and <= 'Z']
        && SourceText.Clean(text, MaxText + 1) is { Length: >= MinText and <= MaxText } clean
            ? new SearchCatalogPostingsQuery(countryCode, clean)
            : null;

    public static ValidationProblem Invalid() => TypedResults.ValidationProblem(new Dictionary<string, string[]>
    {
        ["text"] = ["Un pays à deux lettres et un texte de 3 à 200 caractères."],
    });

    public static RemoveCatalogPostingCommand ToCommand(Guid postingId, RemoveCatalogPostingRequest body, ICurrentUser user) =>
        new(user.UserId, postingId, body.Reason);
}