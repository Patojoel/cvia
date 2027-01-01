using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Queries.GetJobCatalogOverview;

/// <summary>UC-119 et UC-122 : l'état des pays préparés et du budget, pour l'administrateur.</summary>
public sealed record GetJobCatalogOverviewQuery : IQuery<JobCatalogOverviewReadModel>;