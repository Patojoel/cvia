using CvIa.Application.Shared;

namespace CvIa.Application.JobSearches.Queries.GetJobSearchOptions;

/// <summary>UC-096 R4 : ce qu'on propose de chercher à partir du CV global, ou du CV adapté <paramref name="TailoredCvId"/>.</summary>
public sealed record GetJobSearchOptionsQuery(Guid UserId, Guid? TailoredCvId, string Language) : IQuery<JobSearchOptionsReadModel>;