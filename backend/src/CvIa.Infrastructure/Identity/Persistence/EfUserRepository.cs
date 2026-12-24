using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Identity.Persistence;

/// <summary>
/// Un compte s'écrit par INSERT (numéro, e-mail vérifié et identifiant Google sont uniques, tranchés par la base). Un compte existant
/// change par sa langue (UC-007a) et par son e-mail et son lien en attente (UC-008, UC-009), avec la <c>version</c> lue comme valeur
/// d'origine ; ce qui ne change pas n'écrit rien.
/// </summary>
internal sealed class EfUserRepository(CvIaDbContext db, OutboxWriter outbox) : IUserRepository
{
    public async Task<User> Get(Guid userId, CancellationToken cancellationToken)
    {
        var record = await db.Users.SingleOrDefaultAsync(user => user.Id == userId, cancellationToken) ?? throw new UserNotFound();
        return await Restore(record, cancellationToken);
    }

    public async Task<User> GetByEmailConfirmation(byte[] tokenHash, CancellationToken cancellationToken)
    {
        var confirmation = await db.UserEmailConfirmations.SingleOrDefaultAsync(c => c.TokenHash == tokenHash, cancellationToken)
            ?? throw new EmailLinkInvalid();
        var record = await db.Users.SingleAsync(user => user.Id == confirmation.UserId, cancellationToken);
        return await Restore(record, cancellationToken);
    }

    public async Task<User?> Find(Guid userId, CancellationToken cancellationToken)
    {
        var record = await db.Users.SingleOrDefaultAsync(user => user.Id == userId, cancellationToken);
        return record is null ? null : await Restore(record, cancellationToken);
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
                record.Version,
                deletion: await DeletionOf(record.Id, cancellationToken));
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
                record.Version,
                google: new GoogleLink(googleId, default),
                deletion: await DeletionOf(record.Id, cancellationToken));
    }

    public Task<bool> EmailIsTaken(string normalizedEmail, CancellationToken cancellationToken) =>
        db.UserEmails.AsNoTracking().AnyAsync(email => email.Email == normalizedEmail && email.VerifiedAt != null, cancellationToken);

    public Task Save(User user, CancellationToken cancellationToken)
    {
        if (!user.IsNew)
        {
            var snapshot = user.ToSnapshot();
            var record = db.Users.Local.Single(r => r.Id == user.Id);
            var language = user.Language.Code();
            var changed = SyncEmail(user.Id, snapshot);
            if (record.UiLanguage != language)
            {
                record.UiLanguage = language;
                changed = true;
            }

            // UC-012 : un compte sans numéro reçoit le numéro prouvé (l'unicité reste celle de ux_users_phone_number).
            var phoneNumber = snapshot.PhoneNumber?.Value;
            if (record.PhoneNumber != phoneNumber)
            {
                record.PhoneNumber = phoneNumber;
                changed = true;
            }

            // UC-007b : le pays change, et le changement s'ajoute à l'historique.
            if (user.NewCountryChange is { } countryChange)
            {
                record.CountryCode = countryChange.ToCountry;
                db.UserCountryChanges.Add(new UserCountryChangeRecord
                {
                    Id = countryChange.Id,
                    UserId = user.Id,
                    FromCountry = countryChange.FromCountry,
                    ToCountry = countryChange.ToCountry,
                    ChangedAt = countryChange.ChangedAt,
                });
                changed = true;
            }

            // UC-010 : la demande de suppression s'insère une fois (clé user_id).
            if (user.IsDeletionNewlyRequested && snapshot.Deletion is { } deletion)
            {
                db.UserDeletions.Add(new UserDeletionRecord { UserId = user.Id, RequestedAt = deletion.RequestedAt, ConfirmedBy = deletion.ConfirmedBy });
                changed = true;
            }

            // UC-013 : le lien Google s'insère une fois ; ux_user_google_identities_google_id tranche une course entre deux comptes.
            if (user.IsGoogleNewlyLinked && snapshot.Google is { } google)
            {
                db.UserGoogleIdentities.Add(UserRecordMapper.ToRecord(user.Id, google));
                changed = true;
            }

            // UC-070, UC-071 : le rôle admin est une ligne présente ou absente.
            changed |= SyncAdminRole(user.Id, snapshot.AdminRole);

            if (changed)
            {
                db.Entry(record).Property(r => r.Version).OriginalValue = user.Version;
                record.Version = user.Version + 1;
            }

            outbox.Add(user.PullEvents());
            return Task.CompletedTask;
        }

        var created = user.ToSnapshot();
        db.Users.Add(UserRecordMapper.ToRecord(created));
        if (created.Registration is not null)
        {
            db.UserRegistrations.Add(UserRecordMapper.ToRecord(created.Id, created.Registration));
        }

        if (created.Email is not null)
        {
            db.UserEmails.Add(UserRecordMapper.ToRecord(created.Id, created.Email));
        }

        if (created.Google is not null)
        {
            db.UserGoogleIdentities.Add(UserRecordMapper.ToRecord(created.Id, created.Google));
        }

        outbox.Add(user.PullEvents());
        return Task.CompletedTask;
    }

    public Task Remove(User user, CancellationToken cancellationToken)
    {
        // Tout ce qui appartient au compte part avec lui : clés étrangères ON DELETE CASCADE (UC-011 R2).
        var record = db.Users.Local.Single(r => r.Id == user.Id);
        db.Entry(record).Property(r => r.Version).OriginalValue = user.Version;
        db.Users.Remove(record);
        foreach (var dependent in db.ChangeTracker.Entries().Where(e => e.Entity is not UserRecord && e.State == EntityState.Unchanged).ToList())
        {
            // Les lignes déjà chargées (e-mail, lien) sont effacées par la base ; EF ne doit pas les réécrire.
            dependent.State = EntityState.Detached;
        }

        outbox.Add(user.PullEvents());
        return Task.CompletedTask;
    }

    private async Task<User> Restore(UserRecord record, CancellationToken cancellationToken)
    {
        var email = await db.UserEmails.SingleOrDefaultAsync(e => e.UserId == record.Id, cancellationToken);
        var confirmation = await db.UserEmailConfirmations.SingleOrDefaultAsync(c => c.UserId == record.Id, cancellationToken);
        var google = await db.UserGoogleIdentities.AsNoTracking().SingleOrDefaultAsync(g => g.UserId == record.Id, cancellationToken);
        var lastCountryChange = await db.UserCountryChanges.AsNoTracking()
            .Where(c => c.UserId == record.Id)
            .OrderByDescending(c => c.ChangedAt)
            .Select(c => (DateTimeOffset?)c.ChangedAt)
            .FirstOrDefaultAsync(cancellationToken);
        var adminRole = await db.UserAdminRoles.SingleOrDefaultAsync(r => r.UserId == record.Id, cancellationToken);
        return User.Restore(
            record.Id,
            record.CountryCode,
            IdentityCodes.ParseLanguage(record.UiLanguage),
            record.PhoneNumber is null ? null : PhoneNumber.FromE164(record.PhoneNumber),
            record.Version,
            email is null ? null : new UserEmail(email.Email, email.VerifiedAt),
            confirmation is null ? null : new EmailConfirmation(confirmation.TokenHash, confirmation.SentAt, confirmation.ExpiresAt),
            google is null ? null : new GoogleLink(google.GoogleId, google.LinkedAt),
            await DeletionOf(record.Id, cancellationToken),
            lastCountryChange,
            adminRole is null ? null : new AdminRole(adminRole.GrantedAt));
    }

    private async Task<UserDeletion?> DeletionOf(Guid userId, CancellationToken cancellationToken)
    {
        var deletion = await db.UserDeletions.AsNoTracking().SingleOrDefaultAsync(d => d.UserId == userId, cancellationToken);
        return deletion is null ? null : new UserDeletion(deletion.RequestedAt, deletion.ConfirmedBy);
    }

    private bool SyncAdminRole(Guid userId, AdminRole? adminRole)
    {
        var record = db.UserAdminRoles.Local.SingleOrDefault(r => r.UserId == userId);
        if (adminRole is not null && record is null)
        {
            db.UserAdminRoles.Add(new UserAdminRoleRecord { UserId = userId, GrantedAt = adminRole.GrantedAt });
            return true;
        }

        if (adminRole is null && record is not null)
        {
            db.UserAdminRoles.Remove(record);
            return true;
        }

        return false;
    }

    /// <summary>Aligne l'adresse et le lien en attente suivis sur l'agrégat ; renvoie <c>true</c> si l'un des deux a changé.</summary>
    private bool SyncEmail(Guid userId, UserSnapshot snapshot)
    {
        var changed = false;
        var email = db.UserEmails.Local.SingleOrDefault(e => e.UserId == userId);
        if (snapshot.Email is { } current)
        {
            if (email is null)
            {
                db.UserEmails.Add(UserRecordMapper.ToRecord(userId, current));
                changed = true;
            }
            else if (email.Email != current.Address || email.VerifiedAt != current.VerifiedAt)
            {
                email.Email = current.Address;
                email.VerifiedAt = current.VerifiedAt;
                changed = true;
            }
        }

        var confirmation = db.UserEmailConfirmations.Local.SingleOrDefault(c => c.UserId == userId);
        if (snapshot.EmailConfirmation is not { } pending)
        {
            if (confirmation is not null)
            {
                db.UserEmailConfirmations.Remove(confirmation);
                changed = true;
            }
        }
        else if (confirmation is null)
        {
            db.UserEmailConfirmations.Add(UserRecordMapper.ToRecord(userId, pending));
            changed = true;
        }
        else if (!confirmation.TokenHash.AsSpan().SequenceEqual(pending.TokenHash) || confirmation.ExpiresAt != pending.ExpiresAt)
        {
            confirmation.TokenHash = pending.TokenHash;
            confirmation.SentAt = pending.SentAt;
            confirmation.ExpiresAt = pending.ExpiresAt;
            changed = true;
        }

        return changed;
    }
}