using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Queries.GetJobSearchMonth;

/// <summary>UC-122 R3 à R5 : ce qu'un mois de recherche a donné, coûté et rapporté.</summary>
/// <param name="Month">Le premier jour du mois.</param>
public sealed record GetJobSearchMonthQuery(DateOnly Month) : IQuery<JobSearchMonthReadModel>;