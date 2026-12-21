using CvIa.Domain.Identity;

namespace CvIa.UnitTests.Fakes;

internal sealed class InMemoryUserRepository : IUserRepository
{
    private readonly List<UserSnapshot> _saved = [];

    public IReadOnlyList<UserSnapshot> Saved => _saved;

    public List<object> Events { get; } = [];

    public void Seed(User user) => _saved.Add(user.ToSnapshot());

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

        Events.AddRange(user.PullEvents());
        return Task.CompletedTask;
    }
}