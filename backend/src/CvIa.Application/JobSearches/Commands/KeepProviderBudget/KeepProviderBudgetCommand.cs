using CvIa.Application.JobSearches.Ports;
using CvIa.Application.Shared;

namespace CvIa.Application.JobSearches.Commands.KeepProviderBudget;

/// <summary>UC-121 R10 : garder ce que le fournisseur a répondu à <paramref name="ReadAt"/>.</summary>
public sealed record KeepProviderBudgetCommand(ProviderUsage Usage, DateTimeOffset ReadAt) : ICommand<KeepProviderBudgetResponse>;