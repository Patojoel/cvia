using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;

namespace CvIa.UnitTests.Fakes;

internal sealed class InMemoryUserRepository : IUserRepository
{
    private readonly List<UserSnapshot> _saved = [];

    public IReadOnlyList<UserSnapshot> Saved => _saved;

    public List<object> Events { get; } = [];

    public void Seed(User user) => _saved.Add(user.ToSnapshot());

    /// <summary>Nombre d'écritures d'un compte existant.</summary>
    public int WriteCount { get; private set; }

    public Task<User> Get(Guid userId, CancellationToken cancellationToken)
    {
        var found = _saved.FirstOrDefault(user => user.Id == userId) ?? throw new UserNotFound();
        return Task.FromResult(User.Restore(found.Id, found.CountryCode, found.Language, found.PhoneNumber, found.Version));
    }

    public Task<User?> FindByPhone(PhoneNumber phoneNumber, CancellationToken cancellationToken)
    {
        var found = _saved.FirstOrDefault(user => user.PhoneNumber == phoneNumber);
        return Task.FromResult(found is null ? null : User.Restore(found.Id, found.CountryCode, found.Language, found.PhoneNumber, found.Version));
    }

    public Task<User?> FindByGoogleId(string googleId, CancellationToken cancellationToken)
    {
        var found = _saved.FirstOrDefault(user => user.Google?.GoogleId == googleId);
        return Task.FromResult(found is null ? null : User.Restore(found.Id, found.CountryCode, found.Language, found.PhoneNumber, found.Version));
    }

    public Task<bool> EmailIsTaken(string normalizedEmail, CancellationToken cancellationToken) =>
        Task.FromResult(_saved.Any(user => user.Email?.Address == normalizedEmail));

    public Task Save(User user, CancellationToken cancellationToken)
    {
        if (user.IsNew)
        {
            _saved.Add(user.ToSnapshot());
        }
        else
        {
            var index = _saved.FindIndex(saved => saved.Id == user.Id);
            if (_saved[index].Language != user.Language)
            {
                _saved[index] = _saved[index] with { Language = user.Language, Version = _saved[index].Version + 1 };
                WriteCount++;
            }
        }

        Events.AddRange(user.PullEvents());
        return Task.CompletedTask;
    }
}