using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobSearches.Ports;

/// <summary>Ce que le fournisseur dit du mois en cours : sa limite, la dépense, et quand il repart de zéro.</summary>
public sealed record ProviderUsage(decimal LimitUsd, decimal UsedUsd, DateTimeOffset RenewsAt);

/// <summary>UC-121 R10 : le budget du fournisseur de recherche.</summary>
public interface IProviderUsage
{
    /// <summary>Null : aucun fournisseur n'est branché.</summary>
    ProviderAllowance? Allowance { get; }

    /// <summary>Null : le fournisseur n'a pas répondu, ou pas de façon lisible. L'adaptateur le journalise.</summary>
    Task<ProviderUsage?> Read(CancellationToken cancellationToken);
}