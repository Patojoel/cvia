namespace CvIa.Application.JobSearches.Commands.RequestJobSearch;

/// <summary>
/// La recherche à suivre par <c>GET /me/job-searches/{id}</c>. <see cref="IsReused"/> : la même recherche a moins de 24 heures, elle se rouvre
/// sans crédit (R10), et <see cref="SearchId"/> est son id.
/// </summary>
public sealed record RequestJobSearchResponse(Guid SearchId, bool IsReused, int Credits);