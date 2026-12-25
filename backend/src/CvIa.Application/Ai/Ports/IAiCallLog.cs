using CvIa.Domain.Ai;

namespace CvIa.Application.Ai.Ports;

/// <summary>
/// UC-082 : les adapters y signalent chaque appel au modèle une fois son issue connue. L'inscription ne lève jamais : une panne ne doit
/// pas faire refaire l'appel, donc payer deux fois.
/// </summary>
public interface IAiCallLog
{
    Task Record(AiCallResult call);
}