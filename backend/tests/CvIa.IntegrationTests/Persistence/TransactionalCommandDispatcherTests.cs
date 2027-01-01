using CvIa.Application.Shared;
using CvIa.Domain.Shared;
using CvIa.Domain.Shared.Errors;
using CvIa.Infrastructure.Shared.DomainEvents;
using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Npgsql;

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

    [Fact]
    public async Task An_id_already_taken_is_a_conflict_that_does_not_name_the_database_constraint()
    {
        var id = Guid.CreateVersion7();
        await Send(new AddProbe(id));

        var conflict = await Assert.ThrowsAsync<UniqueConstraintConflict>(() => Send(new AddProbe(id)));

        Assert.Equal("ALREADY_EXISTS", conflict.Code);
        Assert.DoesNotContain("probes", conflict.Message, StringComparison.Ordinal);
        Assert.Equal(1, await CountProbes(id));
    }

    [Fact]
    public async Task A_row_changed_by_someone_else_in_the_meantime_is_a_concurrency_conflict()
    {
        var id = Guid.CreateVersion7();
        await Send(new AddProbe(id));

        var conflict = await Assert.ThrowsAsync<ConcurrencyConflictError>(() => Send(new ChangeProbeBehindItsOwnBack(id)));

        Assert.Equal("CONCURRENCY_CONFLICT", conflict.Code);
    }

    [Fact]
    public async Task A_missing_parent_row_is_read_again_once_then_the_error_stays_visible()
    {
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => Send(new AddOrphan(Guid.CreateVersion7())));

        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, Assert.IsType<PostgresException>(error.InnerException).SqlState);
        Assert.Equal(1, DispatcherLogs().Count(log => log.Message.Contains("ligne parente", StringComparison.Ordinal)));
        Assert.Equal(1, DispatcherLogs().Count(log => log.Level == LogLevel.Error));
    }

    [Fact]
    public async Task A_recorded_refusal_keeps_what_the_handler_wrote_and_still_reaches_the_caller()
    {
        var id = Guid.CreateVersion7();

        await Assert.ThrowsAsync<ProbeRefusedAndRecorded>(() => Send(new AddProbeThenRefuseAndRecord(id)));

        Assert.Equal(1, await CountProbes(id));
    }

    [Fact]
    public async Task M4_a_recorded_refusal_is_committed_even_when_the_caller_hung_up_meanwhile()
    {
        var id = Guid.CreateVersion7();
        using var hangUp = new CancellationTokenSource();

        await Assert.ThrowsAsync<ProbeRefusedAndRecorded>(() => Send(new AddProbeHangUpThenRefuse(id, hangUp), hangUp.Token));

        Assert.Equal(1, await CountProbes(id));
    }

    [Fact]
    public async Task I1_a_command_that_succeeded_is_committed_even_when_the_caller_hung_up_before_the_commit()
    {
        var id = Guid.CreateVersion7();
        using var hangUp = new CancellationTokenSource();

        await Send(new AddProbeThenHangUp(id, hangUp), hangUp.Token);

        Assert.Equal(1, await CountProbes(id));
    }

    [Fact]
    public async Task A_recorded_refusal_from_a_nested_command_is_kept_with_the_outer_command()
    {
        var outerId = Guid.CreateVersion7();
        var innerId = Guid.CreateVersion7();

        await Assert.ThrowsAsync<ProbeRefusedAndRecorded>(() => Send(new AddProbeThenNestRecordedRefusal(outerId, innerId)));

        Assert.Equal(2, await CountProbes(outerId, innerId));
    }

    [Fact]
    public async Task I1_a_command_in_steps_commits_each_step_on_its_own()
    {
        var firstId = Guid.CreateVersion7();
        var secondId = Guid.CreateVersion7();

        await Assert.ThrowsAsync<ProbeRefused>(() => Send(new AddProbesInSteps(firstId, secondId)));

        Assert.Equal(1, await CountProbes(firstId));
        Assert.Equal(0, await CountProbes(secondId));
    }

    // --- Abonnés synchrones (le premier : le journal d'administration, UC-073) ---

    [Fact]
    public async Task A_subscriber_of_an_interface_writes_in_the_transaction_of_the_command()
    {
        var (id, followUp) = (Guid.CreateVersion7(), Guid.CreateVersion7());

        await Send(new AddProbeAndAnnounce(id, followUp));

        Assert.Equal(2, await CountProbes(id, followUp));
    }

    [Fact]
    public async Task UC073_RC3_a_failing_subscriber_cancels_everything_the_command_wrote()
    {
        var (id, taken) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        await Send(new AddProbe(taken));

        await Assert.ThrowsAsync<UniqueConstraintConflict>(() => Send(new AddProbeAndAnnounce(id, taken)));

        Assert.Equal(0, await CountProbes(id));
    }

    [Fact]
    public async Task A_fact_announced_by_a_nested_command_reaches_its_subscriber()
    {
        var (id, followUp) = (Guid.CreateVersion7(), Guid.CreateVersion7());

        await Send(new AnnounceFromANestedCommand(id, followUp));

        Assert.Equal(2, await CountProbes(id, followUp));
    }

    [Fact]
    public async Task A_fact_announced_inside_a_transaction_opened_by_the_outbox_relay_reaches_its_subscriber()
    {
        var (id, followUp) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ProbeDbContext>();
        var dispatcher = scope.ServiceProvider.GetRequiredService<ICommandDispatcher>();

        await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            await dispatcher.Send(new AddProbeAndAnnounce(id, followUp), cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        });

        Assert.Equal(2, await CountProbes(id, followUp));
    }

    [Fact]
    public async Task A_fact_that_nobody_subscribes_to_is_an_error_and_writes_nothing()
    {
        var id = Guid.CreateVersion7();

        await Assert.ThrowsAsync<InvalidOperationException>(() => Send(new AnnounceWithoutSubscriber(id)));

        Assert.Equal(0, await CountProbes(id));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_command_in_steps_that_leaves_a_fact_unpublished_is_an_error(bool thenSendsAStep)
    {
        var id = Guid.CreateVersion7();

        await Assert.ThrowsAsync<InvalidOperationException>(() => Send(new AnnounceInSteps(id, thenSendsAStep)));

        Assert.Equal(0, await CountProbes(id));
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
                provider.GetRequiredService<DomainEventBuffer>(),
                provider.GetRequiredService<ILogger<TransactionalCommandDispatcher>>()));
        services.AddScoped<ICommandHandler<AddProbe, AddProbeResponse>, AddProbeHandler>();
        services.AddScoped<ICommandHandler<AddProbeThenFail, AddProbeResponse>, AddProbeThenFailHandler>();
        services.AddScoped<ICommandHandler<AddTwoProbes, AddProbeResponse>, AddTwoProbesHandler>();
        services.AddScoped<ICommandHandler<ChangeProbeBehindItsOwnBack, AddProbeResponse>, ChangeProbeBehindItsOwnBackHandler>();
        services.AddScoped<ICommandHandler<AddProbeThenRefuseAndRecord, AddProbeResponse>, AddProbeThenRefuseAndRecordHandler>();
        services.AddScoped<ICommandHandler<AddProbeThenNestRecordedRefusal, AddProbeResponse>, AddProbeThenNestRecordedRefusalHandler>();
        services.AddScoped<ICommandHandler<AddProbeHangUpThenRefuse, AddProbeResponse>, AddProbeHangUpThenRefuseHandler>();
        services.AddScoped<ICommandHandler<AddProbeThenHangUp, AddProbeResponse>, AddProbeThenHangUpHandler>();
        services.AddScoped<ICommandHandler<AddProbesInSteps, AddProbeResponse>, AddProbesInStepsHandler>();
        services.AddScoped<ICommandHandler<AddOrphan, AddProbeResponse>, AddOrphanHandler>();
        services.AddScoped<DomainEventBuffer>();
        services.AddScoped<ICommandHandler<AddProbeAndAnnounce, AddProbeResponse>, AddProbeAndAnnounceHandler>();
        services.AddScoped<ICommandHandler<AnnounceFromANestedCommand, AddProbeResponse>, AnnounceFromANestedCommandHandler>();
        services.AddScoped<ICommandHandler<AnnounceWithoutSubscriber, AddProbeResponse>, AnnounceWithoutSubscriberHandler>();
        services.AddScoped<IDomainEventSubscriber<IProbeFact>, WhenProbeFactHappened>();
        services.AddScoped<ICommandHandler<AnnounceInSteps, AddProbeResponse>, AnnounceInStepsHandler>();
        _services = services.BuildServiceProvider();

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ProbeDbContext>();
        await db.Database.ExecuteSqlAsync(
            $"CREATE TABLE IF NOT EXISTS probes (id uuid PRIMARY KEY, version integer NOT NULL DEFAULT 0)", TestContext.Current.CancellationToken);
        await db.Database.ExecuteSqlAsync(
            $"CREATE TABLE IF NOT EXISTS probe_children (id uuid PRIMARY KEY, probe_id uuid NOT NULL REFERENCES probes (id))",
            TestContext.Current.CancellationToken);
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();

    /// <summary>Une requête HTTP = un scope : un DbContext neuf, comme en production.</summary>
    private Task<TResponse> Send<TResponse>(ICommand<TResponse> command) => Send(command, TestContext.Current.CancellationToken);

    private async Task<TResponse> Send<TResponse>(ICommand<TResponse> command, CancellationToken cancellationToken)
    {
        await using var scope = _services.CreateAsyncScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<ICommandDispatcher>();
        return await dispatcher.Send(command, cancellationToken);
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
        public int Version { get; set; }
    }

    private sealed class ProbeChild
    {
        public Guid Id { get; set; }
        public Guid ProbeId { get; set; }
    }

    private sealed class ProbeDbContext(DbContextOptions<ProbeDbContext> options) : DbContext(options)
    {
        public DbSet<Probe> Probes => Set<Probe>();

        public DbSet<ProbeChild> ProbeChildren => Set<ProbeChild>();

        protected override void OnModelCreating(ModelBuilder modelBuilder) =>
            modelBuilder.Entity<Probe>().Property(probe => probe.Version).IsConcurrencyToken();
    }

    private sealed record AddProbe(Guid Id) : ICommand<AddProbeResponse>;

    private sealed record AddProbeThenFail(Guid Id) : ICommand<AddProbeResponse>;

    private sealed record AddTwoProbes(Guid OuterId, Guid InnerId, bool FailAtTheEnd) : ICommand<AddProbeResponse>;

    private sealed record AddProbeThenRefuseAndRecord(Guid Id) : ICommand<AddProbeResponse>;

    private sealed record AddProbeThenNestRecordedRefusal(Guid OuterId, Guid InnerId) : ICommand<AddProbeResponse>;

    private sealed record ChangeProbeBehindItsOwnBack(Guid Id) : ICommand<AddProbeResponse>;

    private sealed record AddProbeResponse(Guid Id);

    private sealed record AddOrphan(Guid Id) : ICommand<AddProbeResponse>, IRetriedOnConcurrencyConflict;

    private sealed class AddOrphanHandler(ProbeDbContext db) : ICommandHandler<AddOrphan, AddProbeResponse>
    {
        public Task<AddProbeResponse> Handle(AddOrphan command, CancellationToken cancellationToken)
        {
            db.ProbeChildren.Add(new ProbeChild { Id = command.Id, ProbeId = Guid.CreateVersion7() });
            return Task.FromResult(new AddProbeResponse(command.Id));
        }
    }

    private sealed record AddProbesInSteps(Guid FirstId, Guid SecondId) : ICommand<AddProbeResponse>, ICommandInSteps;

    /// <summary>Première étape validée, puis la seconde échoue : la première reste.</summary>
    private sealed class AddProbesInStepsHandler(ICommandDispatcher commands) : ICommandHandler<AddProbesInSteps, AddProbeResponse>
    {
        public async Task<AddProbeResponse> Handle(AddProbesInSteps command, CancellationToken cancellationToken)
        {
            await commands.Send(new AddProbe(command.FirstId), cancellationToken);
            return await commands.Send(new AddProbeThenFail(command.SecondId), cancellationToken);
        }
    }

    private interface IProbeFact : IDomainEvent
    {
        Guid FollowUpId { get; }
    }

    private sealed record ProbeFactHappened(Guid FollowUpId) : IProbeFact
    {
        public DateTimeOffset OccurredAt => DateTimeOffset.UnixEpoch;
    }

    private sealed record UnheardFact : IDomainEvent
    {
        public DateTimeOffset OccurredAt => DateTimeOffset.UnixEpoch;
    }

    private sealed record AddProbeAndAnnounce(Guid Id, Guid FollowUpId) : ICommand<AddProbeResponse>;

    private sealed record AnnounceFromANestedCommand(Guid Id, Guid FollowUpId) : ICommand<AddProbeResponse>;

    private sealed record AnnounceWithoutSubscriber(Guid Id) : ICommand<AddProbeResponse>;

    private sealed class AddProbeAndAnnounceHandler(ProbeDbContext db, DomainEventBuffer events)
        : ICommandHandler<AddProbeAndAnnounce, AddProbeResponse>
    {
        public Task<AddProbeResponse> Handle(AddProbeAndAnnounce command, CancellationToken cancellationToken)
        {
            db.Probes.Add(new Probe { Id = command.Id });
            events.Add(new ProbeFactHappened(command.FollowUpId));
            return Task.FromResult(new AddProbeResponse(command.Id));
        }
    }

    private sealed class AnnounceFromANestedCommandHandler(ICommandDispatcher commands)
        : ICommandHandler<AnnounceFromANestedCommand, AddProbeResponse>
    {
        public Task<AddProbeResponse> Handle(AnnounceFromANestedCommand command, CancellationToken cancellationToken) =>
            commands.Send(new AddProbeAndAnnounce(command.Id, command.FollowUpId), cancellationToken);
    }

    private sealed class AnnounceWithoutSubscriberHandler(ProbeDbContext db, DomainEventBuffer events)
        : ICommandHandler<AnnounceWithoutSubscriber, AddProbeResponse>
    {
        public Task<AddProbeResponse> Handle(AnnounceWithoutSubscriber command, CancellationToken cancellationToken)
        {
            db.Probes.Add(new Probe { Id = command.Id });
            events.Add(new UnheardFact());
            return Task.FromResult(new AddProbeResponse(command.Id));
        }
    }

    private sealed class WhenProbeFactHappened(ICommandDispatcher commands) : IDomainEventSubscriber<IProbeFact>
    {
        public Task Handle(IProbeFact domainEvent, CancellationToken cancellationToken) =>
            commands.Send(new AddProbe(domainEvent.FollowUpId), cancellationToken);
    }

    private sealed record AnnounceInSteps(Guid Id, bool ThenSendsAStep) : ICommand<AddProbeResponse>, ICommandInSteps;

    /// <summary>Contraire au contrat d'une commande en étapes : un fait mis en attente hors de ses commandes.</summary>
    private sealed class AnnounceInStepsHandler(ICommandDispatcher commands, DomainEventBuffer events)
        : ICommandHandler<AnnounceInSteps, AddProbeResponse>
    {
        public async Task<AddProbeResponse> Handle(AnnounceInSteps command, CancellationToken cancellationToken)
        {
            events.Add(new ProbeFactHappened(Guid.CreateVersion7()));
            return command.ThenSendsAStep
                ? await commands.Send(new AddProbe(command.Id), cancellationToken)
                : new AddProbeResponse(command.Id);
        }
    }

    private sealed class ProbeRefused() : BusinessRuleViolation("PROBE_REFUSED", "La sonde refuse l'action.");

    private sealed class ProbeRefusedAndRecorded()
        : BusinessRuleViolation("PROBE_REFUSED_AND_RECORDED", "La sonde refuse et garde une trace."), IRecordedRefusal;

    private sealed record AddProbeHangUpThenRefuse(Guid Id, CancellationTokenSource HangUp) : ICommand<AddProbeResponse>;

    private sealed record AddProbeThenHangUp(Guid Id, CancellationTokenSource HangUp) : ICommand<AddProbeResponse>;

    private sealed class AddProbeHangUpThenRefuseHandler(ProbeDbContext db) : ICommandHandler<AddProbeHangUpThenRefuse, AddProbeResponse>
    {
        public async Task<AddProbeResponse> Handle(AddProbeHangUpThenRefuse command, CancellationToken cancellationToken)
        {
            db.Probes.Add(new Probe { Id = command.Id });
            await command.HangUp.CancelAsync();
            throw new ProbeRefusedAndRecorded();
        }
    }

    private sealed class AddProbeThenHangUpHandler(ProbeDbContext db) : ICommandHandler<AddProbeThenHangUp, AddProbeResponse>
    {
        public async Task<AddProbeResponse> Handle(AddProbeThenHangUp command, CancellationToken cancellationToken)
        {
            db.Probes.Add(new Probe { Id = command.Id });
            await command.HangUp.CancelAsync();
            return new AddProbeResponse(command.Id);
        }
    }

    private sealed class AddProbeThenRefuseAndRecordHandler(ProbeDbContext db)
        : ICommandHandler<AddProbeThenRefuseAndRecord, AddProbeResponse>
    {
        public Task<AddProbeResponse> Handle(AddProbeThenRefuseAndRecord command, CancellationToken cancellationToken)
        {
            db.Probes.Add(new Probe { Id = command.Id });
            throw new ProbeRefusedAndRecorded();
        }
    }

    private sealed class AddProbeThenNestRecordedRefusalHandler(ProbeDbContext db, ICommandDispatcher commands)
        : ICommandHandler<AddProbeThenNestRecordedRefusal, AddProbeResponse>
    {
        public async Task<AddProbeResponse> Handle(AddProbeThenNestRecordedRefusal command, CancellationToken cancellationToken)
        {
            db.Probes.Add(new Probe { Id = command.OuterId });
            return await commands.Send(new AddProbeThenRefuseAndRecord(command.InnerId), cancellationToken);
        }
    }

    private sealed class ChangeProbeBehindItsOwnBackHandler(ProbeDbContext db) : ICommandHandler<ChangeProbeBehindItsOwnBack, AddProbeResponse>
    {
        public async Task<AddProbeResponse> Handle(ChangeProbeBehindItsOwnBack command, CancellationToken cancellationToken)
        {
            var probe = await db.Probes.SingleAsync(p => p.Id == command.Id, cancellationToken);
            await db.Database.ExecuteSqlAsync($"UPDATE probes SET version = version + 1 WHERE id = {command.Id}", cancellationToken);
            probe.Version = 99;
            return new AddProbeResponse(command.Id);
        }
    }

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