using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Identity.Persistence;

/// <summary>
/// Un compte s'écrit par INSERT (numéro, e-mail et identifiant Google sont uniques, tranchés par la base). Un compte existant ne change
/// que par sa langue (UC-007a), avec la <c>version</c> lue comme valeur d'origine ; la même langue n'écrit rien.
/// </summary>
internal sealed class EfUserRepository(CvIaDbContext db, OutboxWriter outbox) : IUserRepository
{
    public async Task<User> Get(Guid userId, CancellationToken cancellationToken)
    {
        var record = await db.Users.SingleOrDefaultAsync(user => user.Id == userId, cancellationToken) ?? throw new UserNotFound();
        return User.Restore(
            record.Id,
            record.CountryCode,
            IdentityCodes.ParseLanguage(record.UiLanguage),
            record.PhoneNumber is null ? null : PhoneNumber.FromE164(record.PhoneNumber),
            record.Version);
    }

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
            var record = db.Users.Local.Single(r => r.Id == user.Id);
            var language = user.Language.Code();
            if (record.UiLanguage != language)
            {
                record.UiLanguage = language;
                db.Entry(record).Property(r => r.Version).OriginalValue = user.Version;
                record.Version = user.Version + 1;
            }

            outbox.Add(user.PullEvents());
            return Task.CompletedTask;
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