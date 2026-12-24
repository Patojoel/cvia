using CvIa.Domain.Admin;

namespace CvIa.UnitTests.Fakes;

/// <summary>Comme la table : en ajout seul.</summary>
internal sealed class InMemoryAdminAuditRepository : IAdminAuditRepository
{
    private readonly List<AdminAuditEntry> _entries = [];

    public IReadOnlyList<AdminAuditEntry> Entries => _entries;

    public Task Add(AdminAuditEntry entry, CancellationToken cancellationToken)
    {
        _entries.Add(entry);
        return Task.CompletedTask;
    }
}