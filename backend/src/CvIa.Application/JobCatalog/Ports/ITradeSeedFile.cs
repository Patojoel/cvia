using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Ports;

/// <summary>Les données de départ des métiers, livrées avec le service.</summary>
public interface ITradeSeedFile
{
    IReadOnlyList<TradeSeed> Read();
}