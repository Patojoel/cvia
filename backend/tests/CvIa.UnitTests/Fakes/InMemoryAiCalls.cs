using CvIa.Application.Ai.Ports;
using CvIa.Domain.Ai;

namespace CvIa.UnitTests.Fakes;

/// <summary>Les appels inscrits, et des tarifs par modèle : le plus récent déjà en vigueur, comme la base.</summary>
internal sealed class InMemoryAiCalls : IAiCallRepository, IAiModelPrices
{
    private readonly List<(string Model, DateTimeOffset ValidFrom, AiModelPrice Price)> _prices = [];

    public List<AiCall> Calls { get; } = [];

    public void Price(string model, DateTimeOffset validFrom, long input, long output) =>
        _prices.Add((model, validFrom, new AiModelPrice(input, output)));

    public Task Add(AiCall call, CancellationToken cancellationToken)
    {
        Calls.Add(call);
        return Task.CompletedTask;
    }

    public Task<AiModelPrice?> At(string model, DateTimeOffset at, CancellationToken cancellationToken) =>
        Task.FromResult(_prices.Where(p => p.Model == model && p.ValidFrom <= at).OrderByDescending(p => p.ValidFrom)
            .Select(p => p.Price).FirstOrDefault());
}