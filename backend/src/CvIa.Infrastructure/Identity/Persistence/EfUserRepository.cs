using CvIa.Domain.Identity;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Identity.Persistence;

/// <summary>Écriture seulement par INSERT : un compte n'est jamais réécrit (numéro, e-mail et identifiant Google sont uniques, tranchés par la base).</summary>
internal sealed class EfUserRepository(CvIaDbContext db, OutboxWriter outbox) : IUserRepository
{
    public async Task<User?> FindByPhone(PhoneNumber phoneNumber, CancellationToken cancellationToken)
    {
        var value = phoneNumber.Value;
        var record = await db.Users.AsNoTracking().FirstOrDefaultAsync(user => user.PhoneNumber == value, cancellationToken);
        return record is null
            ? null
            : User.Restore(
                record.Id,
                record.CountryCode,
                IdentityCodes.ParseLanguage(record.UiLanguage),
                PhoneNumber.FromE164(record.PhoneNumber!),
                record.Version);
    }

    public async Task<User?> FindByGoogleId(string googleId, CancellationToken cancellationToken)
    {
        var record = await (
            from user in db.Users.AsNoTracking()
            join link in db.UserGoogleIdentities.AsNoTracking() on user.Id equals link.UserId
            where link.GoogleId == googleId
            select user).FirstOrDefaultAsync(cancellationToken);
        return record is null
            ? null
            : User.Restore(
                record.Id,
                record.CountryCode,
                IdentityCodes.ParseLanguage(record.UiLanguage),
                record.PhoneNumber is null ? null : PhoneNumber.FromE164(record.PhoneNumber),
                record.Version);
    }

    public Task<bool> EmailIsTaken(string normalizedEmail, CancellationToken cancellationToken) =>
        db.UserEmails.AsNoTracking().AnyAsync(email => email.Email == normalizedEmail, cancellationToken);

    public Task Save(User user, CancellationToken cancellationToken)
    {
        if (!user.IsNew)
        {
            throw new InvalidOperationException("Un compte existant ne se modifie pas dans ce lot.");
        }

        var snapshot = user.ToSnapshot();
        db.Users.Add(UserRecordMapper.ToRecord(snapshot));
        if (snapshot.Registration is not null)
        {
            db.UserRegistrations.Add(UserRecordMapper.ToRecord(snapshot.Id, snapshot.Registration));
        }

        if (snapshot.Email is not null)
        {
            db.UserEmails.Add(UserRecordMapper.ToRecord(snapshot.Id, snapshot.Email));
        }

        if (snapshot.Google is not null)
        {
            db.UserGoogleIdentities.Add(UserRecordMapper.ToRecord(snapshot.Id, snapshot.Google));
        }

        outbox.Add(user.PullEvents());
        return Task.CompletedTask;
    }
}