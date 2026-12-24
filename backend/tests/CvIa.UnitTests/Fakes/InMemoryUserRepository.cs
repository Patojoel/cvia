using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;

namespace CvIa.UnitTests.Fakes;

internal sealed class InMemoryUserRepository : IUserRepository
{
    private readonly List<UserSnapshot> _saved = [];
    private readonly Dictionary<Guid, DateTimeOffset> _lastCountryChanges = [];

    public List<CountryChange> CountryChanges { get; } = [];

    public List<Guid> Removed { get; } = [];

    public IReadOnlyList<UserSnapshot> Saved => _saved;

    public List<object> Events { get; } = [];

    public void Seed(User user) => _saved.Add(user.ToSnapshot());

    /// <summary>Nombre d'écritures d'un compte existant.</summary>
    public int WriteCount { get; private set; }

    public Task<User> Get(Guid userId, CancellationToken cancellationToken)
    {
        var found = _saved.FirstOrDefault(user => user.Id == userId) ?? throw new UserNotFound();
        return Task.FromResult(Restore(found));
    }

    public Task<User> GetByEmailConfirmation(byte[] tokenHash, CancellationToken cancellationToken)
    {
        var found = _saved.FirstOrDefault(user => user.EmailConfirmation is { } c && c.TokenHash.SequenceEqual(tokenHash))
            ?? throw new EmailLinkInvalid();
        return Task.FromResult(Restore(found));
    }

    public Task<User?> FindByPhone(PhoneNumber phoneNumber, CancellationToken cancellationToken)
    {
        var found = _saved.FirstOrDefault(user => user.PhoneNumber == phoneNumber);
        return Task.FromResult(found is null ? null : Restore(found));
    }

    public Task<User?> FindByGoogleId(string googleId, CancellationToken cancellationToken)
    {
        var found = _saved.FirstOrDefault(user => user.Google?.GoogleId == googleId);
        return Task.FromResult(found is null ? null : Restore(found));
    }

    public Task<User?> Find(Guid userId, CancellationToken cancellationToken)
    {
        var found = _saved.FirstOrDefault(user => user.Id == userId);
        return Task.FromResult(found is null ? null : Restore(found));
    }

    public Task Remove(User user, CancellationToken cancellationToken)
    {
        _saved.RemoveAll(saved => saved.Id == user.Id);
        Removed.Add(user.Id);
        Events.AddRange(user.PullEvents());
        return Task.CompletedTask;
    }

    /// <summary>Seule une adresse vérifiée est prise (comme l'index unique partiel).</summary>
    public Task<bool> EmailIsTaken(string normalizedEmail, CancellationToken cancellationToken) =>
        Task.FromResult(_saved.Any(user => user.Email?.Address == normalizedEmail && user.Email.VerifiedAt is not null));

    public Task Save(User user, CancellationToken cancellationToken)
    {
        if (user.IsNew)
        {
            _saved.Add(user.ToSnapshot());
        }
        else
        {
            var index = _saved.FindIndex(saved => saved.Id == user.Id);
            var current = user.ToSnapshot();
            var before = _saved[index];
            if (user.NewCountryChange is { } countryChange)
            {
                CountryChanges.Add(countryChange);
                _lastCountryChanges[user.Id] = countryChange.ChangedAt;
            }

            var changed = before.Language != current.Language
                || before.PhoneNumber != current.PhoneNumber
                || before.Email != current.Email
                || before.CountryCode != current.CountryCode
                || before.Deletion != current.Deletion
                || before.Google != current.Google
                || before.AdminRole != current.AdminRole
                || !Same(before.EmailConfirmation, current.EmailConfirmation);
            if (changed)
            {
                _saved[index] = before with
                {
                    Language = current.Language,
                    PhoneNumber = current.PhoneNumber,
                    Email = current.Email,
                    EmailConfirmation = current.EmailConfirmation,
                    CountryCode = current.CountryCode,
                    Deletion = current.Deletion,
                    Google = current.Google,
                    AdminRole = current.AdminRole,
                    Version = before.Version + 1,
                };
                WriteCount++;
            }
        }

        Events.AddRange(user.PullEvents());
        return Task.CompletedTask;
    }

    private User Restore(UserSnapshot found) =>
        User.Restore(
            found.Id,
            found.CountryCode,
            found.Language,
            found.PhoneNumber,
            found.Version,
            found.Email,
            found.EmailConfirmation,
            found.Google,
            found.Deletion,
            _lastCountryChanges.TryGetValue(found.Id, out var last) ? last : null,
            found.AdminRole);

    private static bool Same(EmailConfirmation? a, EmailConfirmation? b) =>
        a is null || b is null
            ? a is null && b is null
            : a.TokenHash.SequenceEqual(b.TokenHash) && a.SentAt == b.SentAt && a.ExpiresAt == b.ExpiresAt;
}