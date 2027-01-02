using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Queries.ListJobSources;

/// <summary>UC-119 : les sources d'un pays, par nom.</summary>
public sealed record ListJobSourcesQuery(string CountryCode, string? Step, PageRequest Page) : IQuery<JobSourcesReadModel>;