namespace CvIa.Application.JobSearches.Ports;

/// <summary>Relit le budget chez le fournisseur et le garde. Ne lève rien d'autre qu'une annulation.</summary>
public interface IProviderBudgetRefresh
{
    Task Refresh(CancellationToken cancellationToken);
}