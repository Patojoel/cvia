using CvIa.Domain.Billing;

namespace CvIa.UnitTests.Fakes;

/// <summary>Garde le solde, sa part offerte, le grand livre et les réservations en mémoire ; les mouvements ne font que s'ajouter.</summary>
internal sealed class InMemoryCreditAccountRepository : ICreditAccountRepository
{
    private readonly Dictionary<Guid, (int Available, int Offered)> _balances = [];
    private readonly List<CreditEntry> _entries = [];
    private readonly Dictionary<Guid, CreditReservation> _reservations = [];

    public IReadOnlyList<CreditEntry> Entries => _entries;

    public IReadOnlyCollection<CreditReservation> Reservations => _reservations.Values;

    public int Saves { get; private set; }

    public int BalanceOf(Guid userId) => _balances.GetValueOrDefault(userId).Available;

    public int OfferedOf(Guid userId) => _balances.GetValueOrDefault(userId).Offered;

    public void Seed(Guid userId, int available, int offered = 0) => _balances[userId] = (available, offered);

    public void SeedEntry(CreditEntry entry) => _entries.Add(entry);

    public Task<CreditAccount?> Find(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(_balances.TryGetValue(userId, out var balance)
            ? CreditAccount.Restore(userId, balance.Available, version: 0, offered: balance.Offered)
            : null);

    public Task<CreditReservation?> FindReservation(Guid userId, Guid reservationId, CancellationToken cancellationToken) =>
        Task.FromResult(_reservations.TryGetValue(reservationId, out var r) && r.UserId == userId ? r : null);

    public Task<CreditReservation?> FindReservationFor(Guid userId, Guid sourceId, CancellationToken cancellationToken) =>
        Task.FromResult(_reservations.Values.SingleOrDefault(r => r.UserId == userId && r.SourceId == sourceId));

    public Task<IReadOnlyList<CreditEntry>> OpenOfferedLots(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<CreditEntry>>(_entries
            .Where(e => e.UserId == userId && e.Kind == CreditEntryKind.WelcomeBonus)
            .Where(lot => !_entries.Any(e => e.Kind == CreditEntryKind.Expiry && e.SourceId == lot.Id))
            .OrderBy(lot => lot.ExpiresAt)
            .ToList());

    public Task Save(CreditAccount account, CancellationToken cancellationToken)
    {
        Saves++;
        _balances[account.Id] = (account.Available, account.Offered);
        _entries.AddRange(account.NewEntries);
        foreach (var reservation in account.NewReservations.Concat(account.CompletedReservations))
        {
            _reservations[reservation.Id] = reservation;
        }

        return Task.CompletedTask;
    }
}