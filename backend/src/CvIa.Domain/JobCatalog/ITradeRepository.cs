namespace CvIa.Domain.JobCatalog;

public interface ITradeRepository
{
    /// <summary>Écrit en masse, sans doubler ni effacer : un nom appris par l'IA reste.</summary>
    Task Seed(IReadOnlyList<Trade> trades, IReadOnlyList<TradeName> names, DateTimeOffset at, CancellationToken cancellationToken);

    /// <summary>UC-121 R2 : les noms appris par l'IA ; un nom déjà là garde son origine.</summary>
    Task Learn(IReadOnlyList<TradeName> names, DateTimeOffset at, CancellationToken cancellationToken);
}