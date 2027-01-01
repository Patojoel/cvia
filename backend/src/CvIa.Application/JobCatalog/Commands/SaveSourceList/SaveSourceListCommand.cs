using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Commands.SaveSourceList;

/// <summary>Un lot de liens d'une liste. <c>Listed</c> : le nombre de liens, donné avec le dernier lot seulement.</summary>
public sealed record SaveSourceListCommand(
    Guid ReadingId, Guid SourceId, DateOnly Night, IReadOnlyList<ListedPage> Pages, int? Listed)
    : ICommand<SaveSourceListResponse>;