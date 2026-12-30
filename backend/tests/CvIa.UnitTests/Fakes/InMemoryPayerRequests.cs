using CvIa.Domain.Billing.Payments;

namespace CvIa.UnitTests.Fakes;

/// <summary>Garde en mémoire les demandes faites à chaque numéro payeur.</summary>
internal sealed class InMemoryPayerRequests : IPayerRequests
{
    private readonly List<(string Payer, DateTimeOffset At)> _requests = [];

    public void Seed(string payer, params DateTimeOffset[] dates) => _requests.AddRange(dates.Select(at => (payer, at)));

    public IReadOnlyList<DateTimeOffset> MadeTo(string payer) => [.. _requests.Where(r => r.Payer == payer).Select(r => r.At)];

    public Task<IReadOnlyCollection<DateTimeOffset>> LockAndLoad(PayerPhoneNumber payer, DateTimeOffset since, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyCollection<DateTimeOffset>>([.. MadeTo(payer.E164).Where(at => at > since)]);

    public Task Add(PayerPhoneNumber payer, Payment payment, CancellationToken cancellationToken)
    {
        _requests.Add((payer.E164, payment.RequestedAt));
        return Task.CompletedTask;
    }
}