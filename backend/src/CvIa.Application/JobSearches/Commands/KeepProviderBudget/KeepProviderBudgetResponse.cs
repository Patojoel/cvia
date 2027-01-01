namespace CvIa.Application.JobSearches.Commands.KeepProviderBudget;

/// <summary><see cref="IsKept"/> : faux si une lecture plus récente était déjà là.</summary>
public sealed record KeepProviderBudgetResponse(bool IsKept);