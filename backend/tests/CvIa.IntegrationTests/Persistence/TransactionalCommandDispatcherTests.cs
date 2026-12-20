using CvIa.Application.Shared;
using CvIa.Domain.Shared.Errors;
using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace CvIa.IntegrationTests.Persistence;

public sealed class TransactionalCommandDispatcherTests(PostgresFixture postgres) : IAsyncLifetime
{
    private ServiceProvider _services = null!;

    [Fact]
    public async Task Saves_what_the_handler_added_without_the_handler_saving_itself()
    {
        var id = Guid.CreateVersion7();

        await Send(new AddProbe(id));

        Assert.Equal(1, await CountProbes(id));
    }

    [Fact]
    public async Task Returns_the_response_built_by_the_handler()
    {
        var id = Guid.CreateVersion7();

        var response = await Send(new AddProbe(id));

        Assert.Equal(new AddProbeResponse(id), response);
    }

    [Fact]
    public async Task Writes_nothing_and_lets_the_error_through_when_the_handler_fails()
    {
        var id = Guid.CreateVersion7();

        await Assert.ThrowsAsync<ProbeRefused>(() => Send(new AddProbeThenFail(id)));

        Assert.Equal(0, await CountProbes(id));
    }

    [Fact]
    public async Task A_nested_command_is_saved_with_the_command_that_sent_it()
    {
        var outerId = Guid.CreateVersion7();
        var innerId = Guid.CreateVersion7();

        await Send(new AddTwoProbes(outerId, innerId, FailAtTheEnd: false));

        Assert.Equal(2, await CountProbes(outerId, innerId));
    }

    [Fact]
    public async Task A_nested_command_is_cancelled_when_the_command_that_sent_it_fails()
    {
        var outerId = Guid.CreateVersion7();
        var innerId = Guid.CreateVersion7();

        await Assert.ThrowsAsync<ProbeRefused>(() => Send(new AddTwoProbes(outerId, innerId, FailAtTheEnd: true)));

        Assert.Equal(0, await CountProbes(outerId, innerId));
    }

    [Fact]
    public async Task Logs_the_command_name_and_duration_but_never_its_content()
    {
        var id = Guid.CreateVersion7();

        await Send(new AddProbe(id));

        var log = Assert.Single(DispatcherLogs());
        Assert.Equal(LogLevel.Information, log.Level);
        Assert.Contains("AddProbe", log.Message, StringComparison.Ordinal);
        Assert.Contains("ms", log.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(id.ToString(), log.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Logs_a_refused_command_with_its_error_code()
    {
        await Assert.ThrowsAsync<ProbeRefused>(() => Send(new AddProbeThenFail(Guid.CreateVersion7())));

        var log = Assert.Single(DispatcherLogs());
        Assert.Equal(LogLevel.Warning, log.Level);
        Assert.Contains("AddProbeThenFail", log.Message, StringComparison.Ordinal);
        Assert.Contains("PROBE_REFUSED", log.Message, StringComparison.Ordinal);
    }

    public async ValueTask InitializeAsync()
    {
        var services = new ServiceCollection();
        services.AddFakeLogging();
        services.AddDbContext<ProbeDbContext>(options => options
            .UseNpgsql(postgres.ConnectionString, npgsql => npgsql.EnableRetryOnFailure())
            .UseSnakeCaseNamingConvention());
        services.AddScoped<ICommandDispatcher>(provider =>
            new TransactionalCommandDispatcher(
                provider.GetRequiredService<ProbeDbContext>(),
                provider,
                provider.GetRequiredService<ILogger<TransactionalCommandDispatcher>>()));
        services.AddScoped<ICommandHandler<AddProbe, AddProbeResponse>, AddProbeHandler>();
        services.AddScoped<ICommandHandler<AddProbeThenFail, AddProbeResponse>, AddProbeThenFailHandler>();
        services.AddScoped<ICommandHandler<AddTwoProbes, AddProbeResponse>, AddTwoProbesHandler>();
        _services = services.BuildServiceProvider();

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ProbeDbContext>();
        await db.Database.ExecuteSqlAsync(
            $"CREATE TABLE IF NOT EXISTS probes (id uuid PRIMARY KEY)", TestContext.Current.CancellationToken);
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();

    /// <summary>Une requête HTTP = un scope : un DbContext neuf, comme en production.</summary>
    private async Task<TResponse> Send<TResponse>(ICommand<TResponse> command)
    {
        await using var scope = _services.CreateAsyncScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<ICommandDispatcher>();
        return await dispatcher.Send(command, TestContext.Current.CancellationToken);
    }

    private List<FakeLogRecord> DispatcherLogs() =>
        _services.GetFakeLogCollector().GetSnapshot()
            .Where(log => log.Category == typeof(TransactionalCommandDispatcher).FullName)
            .ToList();

    /// <summary>Relit la base avec un autre DbContext : on voit ce qui a vraiment été validé.</summary>
    private async Task<int> CountProbes(params Guid[] ids)
    {
        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ProbeDbContext>();
        return await db.Probes.CountAsync(probe => ids.Contains(probe.Id), TestContext.Current.CancellationToken);
    }

    // --- Une table et des commandes d'exemple, propres à ce test ---

    private sealed class Probe
    {
        public Guid Id { get; set; }
    }

    private sealed class ProbeDbContext(DbContextOptions<ProbeDbContext> options) : DbContext(options)
    {
        public DbSet<Probe> Probes => Set<Probe>();
    }

    private sealed record AddProbe(Guid Id) : ICommand<AddProbeResponse>;

    private sealed record AddProbeThenFail(Guid Id) : ICommand<AddProbeResponse>;

    private sealed record AddTwoProbes(Guid OuterId, Guid InnerId, bool FailAtTheEnd) : ICommand<AddProbeResponse>;

    private sealed record AddProbeResponse(Guid Id);

    private sealed class ProbeRefused() : BusinessRuleViolation("PROBE_REFUSED", "La sonde refuse l'action.");

    private sealed class AddProbeHandler(ProbeDbContext db) : ICommandHandler<AddProbe, AddProbeResponse>
    {
        public Task<AddProbeResponse> Handle(AddProbe command, CancellationToken cancellationToken)
        {
            db.Probes.Add(new Probe { Id = command.Id });
            return Task.FromResult(new AddProbeResponse(command.Id));
        }
    }

    private sealed class AddProbeThenFailHandler(ProbeDbContext db) : ICommandHandler<AddProbeThenFail, AddProbeResponse>
    {
        public Task<AddProbeResponse> Handle(AddProbeThenFail command, CancellationToken cancellationToken)
        {
            db.Probes.Add(new Probe { Id = command.Id });
            throw new ProbeRefused();
        }
    }

    private sealed class AddTwoProbesHandler(ProbeDbContext db, ICommandDispatcher commands)
        : ICommandHandler<AddTwoProbes, AddProbeResponse>
    {
        public async Task<AddProbeResponse> Handle(AddTwoProbes command, CancellationToken cancellationToken)
        {
            await commands.Send(new AddProbe(command.InnerId), cancellationToken);
            await db.SaveChangesAsync(cancellationToken); // force l'écriture en base de la sonde intérieure

            db.Probes.Add(new Probe { Id = command.OuterId });
            return command.FailAtTheEnd ? throw new ProbeRefused() : new AddProbeResponse(command.OuterId);
        }
    }
}