using CvIa.Infrastructure.Identity.Persistence;
using CvIa.Infrastructure.Shared.Outbox;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Shared.Persistence;

public sealed class CvIaDbContext(DbContextOptions<CvIaDbContext> options) : DbContext(options)
{
    internal DbSet<OutboxMessageRecord> OutboxMessages => Set<OutboxMessageRecord>();

    internal DbSet<ProcessedEventRecord> ProcessedEvents => Set<ProcessedEventRecord>();

    internal DbSet<CountryRecord> Countries => Set<CountryRecord>();

    internal DbSet<OneTimeCodeRecord> OneTimeCodes => Set<OneTimeCodeRecord>();

    internal DbSet<OneTimeCodeCompletedStepRecord> OneTimeCodeCompletedSteps => Set<OneTimeCodeCompletedStepRecord>();

    internal DbSet<OneTimeCodeStateRecord> OneTimeCodeStates => Set<OneTimeCodeStateRecord>();

    internal DbSet<UserRecord> Users => Set<UserRecord>();

    internal DbSet<UserRegistrationRecord> UserRegistrations => Set<UserRegistrationRecord>();

    internal DbSet<UserEmailRecord> UserEmails => Set<UserEmailRecord>();

    internal DbSet<UserGoogleIdentityRecord> UserGoogleIdentities => Set<UserGoogleIdentityRecord>();

    internal DbSet<UserEmailConfirmationRecord> UserEmailConfirmations => Set<UserEmailConfirmationRecord>();

    internal DbSet<SessionRecord> Sessions => Set<SessionRecord>();

    internal DbSet<SessionStateRecord> SessionStates => Set<SessionStateRecord>();

    internal DbSet<SessionCompletedStepRecord> SessionCompletedSteps => Set<SessionCompletedStepRecord>();

    internal DbSet<SessionRefreshTokenRecord> SessionRefreshTokens => Set<SessionRefreshTokenRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.ApplyConfigurationsFromAssembly(typeof(CvIaDbContext).Assembly);
}