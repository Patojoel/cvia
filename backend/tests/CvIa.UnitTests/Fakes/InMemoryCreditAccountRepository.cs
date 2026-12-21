using CvIa.Domain.Billing;

namespace CvIa.UnitTests.Fakes;

/// <summary>Garde le solde et le grand livre en mémoire ; les mouvements ne font que s'ajouter.</summary>
internal sealed class InMemoryCreditAccountRepository : ICreditAccountRepository
{
    private readonly Dictionary<Guid, int> _balances = [];
    private readonly List<CreditEntry> _entries = [];

    public IReadOnlyList<CreditEntry> Entries => _entries;

    public int BalanceOf(Guid userId) => _balances.GetValueOrDefault(userId);

    public void Seed(Guid userId, int available) => _balances[userId] = available;

    public Task<CreditAccount?> Find(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(_balances.TryGetValue(userId, out var available) ? CreditAccount.Restore(userId, available, version: 0) : null);

    public Task Save(CreditAccount account, CancellationToken cancellationToken)
    {
        _balances[account.Id] = account.Available;
        _entries.AddRange(account.NewEntries);
        return Task.CompletedTask;
    }
}