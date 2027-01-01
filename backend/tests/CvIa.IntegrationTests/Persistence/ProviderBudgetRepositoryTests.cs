using CvIa.Domain.JobSearches;
using CvIa.Infrastructure.JobSearches.Persistence;
using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;

namespace CvIa.IntegrationTests.Persistence;

/// <summary>UC-121 R10 sur PostgreSQL : la ligne du budget est verrouillée jusqu'à la fin de la transaction.</summary>
public sealed class ProviderBudgetRepositoryTests(PostgresFixture postgres)
{
    private static readonly DateTimeOffset ReadAt = new(2026, 12, 30, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task A_second_reservation_waits_until_the_first_is_written()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var connectionString = await postgres.CreateMigratedDatabase();
        var budget = ProviderBudget.Read(5, 1, ReadAt.AddDays(20), ReadAt);
        await using (var setup = Context(connectionString))
        {
            await new EfProviderBudgetRepository(setup).Save(budget, cancellationToken);
            await setup.SaveChangesAsync(cancellationToken);
        }

        await using var first = Context(connectionString);
        await using var second = Context(connectionString);
        await using var held = await first.Database.BeginTransactionAsync(cancellationToken);
        await using var waiting = await second.Database.BeginTransactionAsync(cancellationToken);
        Assert.Equal(budget, await new EfProviderBudgetRepository(first).Lock(ProviderBudget.Apify, cancellationToken));

        var locked = new EfProviderBudgetRepository(second).Lock(ProviderBudget.Apify, cancellationToken);
        Assert.NotSame(locked, await Task.WhenAny(locked, Task.Delay(TimeSpan.FromSeconds(1), cancellationToken)));

        await held.CommitAsync(cancellationToken);
        Assert.Equal(budget, await locked);
    }

    // Sans nouvelle tentative automatique : le test ouvre lui-même ses transactions.
    private static CvIaDbContext Context(string connectionString) =>
        new(new DbContextOptionsBuilder<CvIaDbContext>().UseNpgsql(connectionString).UseSnakeCaseNamingConvention().Options);
}