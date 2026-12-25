using CvIa.Application.Shared;

namespace CvIa.Application.Admin.Queries.ListPrompts;

/// <summary>UC-084 : les consignes, leurs versions livrées et ce que chacune a coûté.</summary>
public sealed record ListPromptsQuery : IQuery<PromptsReadModel>;