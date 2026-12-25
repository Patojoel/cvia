using CvIa.Application.Shared;

namespace CvIa.Application.Admin.Queries.GetAiCosts;

/// <summary>UC-083 : les coûts IA d'une période, <paramref name="From"/> comprise et <paramref name="To"/> exclue.</summary>
public sealed record GetAiCostsQuery(DateTimeOffset From, DateTimeOffset To, string GroupBy) : IQuery<AiCostsReadModel>;