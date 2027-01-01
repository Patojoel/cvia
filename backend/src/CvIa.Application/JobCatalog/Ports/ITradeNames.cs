using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Ports;

/// <summary>UC-121 R2 : des clés de noms aux codes de métier. Une clé inconnue est absente de la réponse.</summary>
public interface ITradeNames
{
    Task<IReadOnlyDictionary<string, KnownTradeName>> Find(IReadOnlyCollection<string> keys, CancellationToken cancellationToken);
}