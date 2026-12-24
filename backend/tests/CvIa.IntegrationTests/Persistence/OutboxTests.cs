using CvIa.Application.Shared;
using CvIa.Domain.Shared;
using CvIa.Domain.Shared.Errors;
using CvIa.Infrastructure;
using CvIa.Infrastructure.Shared.DomainEvents;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Time.Testing;

namespace CvIa.IntegrationTests.Persistence;

public sealed class OutboxTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly DateTimeOffset Start = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _time = new(Start);
    private readonly ProbeInbox _inbox = new();
    private ServiceProvider _services = null!;

    public async ValueTask InitializeAsync() => _services = await BuildServices(new Dictionary<string, string?>(), useFakeTime: true);

    public ValueTask DisposeAsync() => _services.DisposeAsync();

    [Fact]
    public async Task A_command_that_records_an_event_leaves_one_pending_message_in_the_same_transaction()
    {
        var probeId = Guid.CreateVersion7();

        await Send(new RecordEvents([new ProbeHappened(probeId, Start)], FailAtTheEnd: false));

        var message = Assert.Single(await Messages());
        Assert.Equal("probe.happened", message.Type);
        Assert.Contains(probeId.ToString(), message.Payload, StringComparison.Ordinal);
        Assert.Equal(Start, message.OccurredAt);
        Assert.Null(message.ProcessedAt);
        Assert.Equal(0, message.Attempts);
    }

    [Fact]
    public async Task A_command_that_fails_after_recording_an_event_leaves_no_message()
    {
        await Assert.ThrowsAsync<ProbeRefused>(() =>
            Send(new RecordEvents([new ProbeHappened(Guid.CreateVersion7(), Start)], FailAtTheEnd: true)));

        Assert.Empty(await Messages());
    }

    [Fact]
    public async Task Refuses_an_event_that_is_not_an_integration_event_while_no_synchronous_subscriber_exists()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Send(new RecordEvents([new LocalOnlyHappened(Start)], FailAtTheEnd: false)));

        Assert.Empty(await Messages());
    }

    [Fact]
    public async Task Refuses_an_integration_event_whose_type_was_never_registered()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Send(new RecordEvents([new UnregisteredHappened(Start)], FailAtTheEnd: false)));
    }

    [Fact]
    public async Task The_relay_delivers_a_pending_message_to_its_consumer_and_marks_it_processed()
    {
        var probeId = await RecordProbe();

        var handled = await Relay().ProcessBatch(TestContext.Current.CancellationToken);

        Assert.Equal(1, handled);
        Assert.Equal([probeId], _inbox.FirstDeliveries);
        Assert.Equal(Start, Assert.Single(await Messages()).ProcessedAt);
        Assert.Equal(1, await CountEffects(probeId));
    }

    [Fact]
    public async Task A_message_nobody_listens_to_is_marked_processed_at_once()
    {
        await Send(new RecordEvents([new LonelyHappened(Start)], FailAtTheEnd: false));

        await Relay().ProcessBatch(TestContext.Current.CancellationToken);

        Assert.Equal(Start, Assert.Single(await Messages()).ProcessedAt);
    }

    [Fact]
    public async Task A_failing_consumer_is_retried_after_a_doubling_delay_and_never_before()
    {
        _inbox.FirstConsumerFailures = 2;
        var probeId = await RecordProbe();
        var relay = Relay();
        var ct = TestContext.Current.CancellationToken;

        await relay.ProcessBatch(ct);
        var afterFirstFailure = Assert.Single(await Messages());
        Assert.Equal(1, afterFirstFailure.Attempts);
        Assert.Equal(Start.AddSeconds(2), afterFirstFailure.NextAttemptAt);
        Assert.Null(afterFirstFailure.ProcessedAt);

        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(0, await relay.ProcessBatch(ct));

        _time.Advance(TimeSpan.FromSeconds(1));
        await relay.ProcessBatch(ct);
        var afterSecondFailure = Assert.Single(await Messages());
        Assert.Equal(2, afterSecondFailure.Attempts);
        Assert.Equal(Start.AddSeconds(2 + 4), afterSecondFailure.NextAttemptAt);

        _time.Advance(TimeSpan.FromSeconds(4));
        await relay.ProcessBatch(ct);
        Assert.Equal(Start.AddSeconds(6), Assert.Single(await Messages()).ProcessedAt);
        Assert.Equal(3, _inbox.FirstDeliveryCount);
        Assert.Equal(1, await CountEffects(probeId));
    }

    [Fact]
    public async Task A_failed_delivery_leaves_no_trace_of_its_effect()
    {
        _inbox.FirstConsumerFailures = 1;
        var probeId = await RecordProbe();

        await Relay().ProcessBatch(TestContext.Current.CancellationToken);

        Assert.Equal(0, await CountEffects(probeId));
    }

    [Fact]
    public async Task A_consumer_that_already_handled_the_message_is_not_called_again_when_another_one_failed()
    {
        _inbox.SecondConsumerFailures = 1;
        await RecordProbe();
        var relay = Relay();
        var ct = TestContext.Current.CancellationToken;

        await relay.ProcessBatch(ct);
        _time.Advance(TimeSpan.FromSeconds(2));
        await relay.ProcessBatch(ct);

        Assert.Equal(1, _inbox.FirstDeliveryCount);
        Assert.Equal(2, _inbox.SecondDeliveryCount);
        Assert.NotNull(Assert.Single(await Messages()).ProcessedAt);
    }

    [Fact]
    public async Task A_message_delivered_a_second_time_does_not_repeat_its_effect()
    {
        var probeId = await RecordProbe();
        var relay = Relay();
        var ct = TestContext.Current.CancellationToken;
        await relay.ProcessBatch(ct);

        await using (var scope = _services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();
            await db.OutboxMessages.ExecuteUpdateAsync(
                set => set.SetProperty(m => m.ProcessedAt, (DateTimeOffset?)null).SetProperty(m => m.Attempts, 0).SetProperty(m => m.NextAttemptAt, Start), ct);
        }

        await relay.ProcessBatch(ct);

        Assert.Equal(1, _inbox.FirstDeliveryCount);
        Assert.Equal(1, await CountEffects(probeId));
        Assert.NotNull(Assert.Single(await Messages()).ProcessedAt);
    }

    [Fact]
    public async Task A_message_is_given_up_after_the_maximum_number_of_attempts()
    {
        await using var services = await BuildServices(new Dictionary<string, string?> { ["Outbox:MaxAttempts"] = "2" }, useFakeTime: true);
        _inbox.FirstConsumerFailures = 100;
        await Send(services, new RecordEvents([new ProbeHappened(Guid.CreateVersion7(), Start)], FailAtTheEnd: false));
        var relay = services.GetRequiredService<OutboxProcessor>();
        var ct = TestContext.Current.CancellationToken;

        await relay.ProcessBatch(ct);
        _time.Advance(TimeSpan.FromSeconds(2));
        await relay.ProcessBatch(ct);
        _time.Advance(TimeSpan.FromHours(1));
        var handledAfterwards = await relay.ProcessBatch(ct);

        Assert.Equal(0, handledAfterwards);
        Assert.Equal(2, _inbox.FirstDeliveryCount);
    }

    [Fact]
    public async Task A_message_being_delivered_is_not_handed_to_a_second_relay()
    {
        var relay = Relay();
        var handledByTheOtherRelay = -1;
        _inbox.DuringFirstDelivery = async ct => handledByTheOtherRelay = await relay.ProcessBatch(ct);
        await RecordProbe();

        await relay.ProcessBatch(TestContext.Current.CancellationToken);

        Assert.Equal(0, handledByTheOtherRelay);
        Assert.Equal(1, _inbox.FirstDeliveryCount);
    }

    [Fact]
    public async Task Two_relays_working_together_deliver_each_message_exactly_once()
    {
        await using var services = await BuildServices(new Dictionary<string, string?> { ["Outbox:BatchSize"] = "5" }, useFakeTime: true);
        for (var i = 0; i < 10; i++)
        {
            await Send(services, new RecordEvents([new ProbeHappened(Guid.CreateVersion7(), Start.AddSeconds(i))], FailAtTheEnd: false));
        }

        var relay = services.GetRequiredService<OutboxProcessor>();
        var ct = TestContext.Current.CancellationToken;
        var handled = await Task.WhenAll(relay.ProcessBatch(ct), relay.ProcessBatch(ct));

        Assert.Equal(10, handled.Sum());
        Assert.Equal(10, _inbox.FirstDeliveryCount);
        Assert.Equal(10, _inbox.FirstDeliveries.Distinct().Count());
    }

    [Fact]
    public async Task Purge_removes_messages_processed_more_than_seven_days_ago_with_their_processed_events_and_keeps_the_rest()
    {
        var oldProcessed = Guid.CreateVersion7();
        var recentProcessed = Guid.CreateVersion7();
        var oldPending = Guid.CreateVersion7();
        await InsertMessage(oldProcessed, processedAt: Start.AddDays(-8));
        await InsertMessage(recentProcessed, processedAt: Start.AddDays(-6));
        await InsertMessage(oldPending, processedAt: null);
        await InsertProcessedEvent(oldProcessed);
        await InsertProcessedEvent(recentProcessed);

        var deleted = await Relay().PurgeProcessed(TestContext.Current.CancellationToken);

        Assert.Equal(1, deleted);
        Assert.Equivalent(new[] { recentProcessed, oldPending }, (await Messages()).Select(m => m.Id));
        Assert.Equal([recentProcessed], await ProcessedEventIds());
    }

    [Fact]
    public async Task The_background_service_delivers_pending_messages_by_itself()
    {
        await using var services = await BuildServices(new Dictionary<string, string?> { ["Outbox:PollIntervalSeconds"] = "1" }, useFakeTime: false);
        await Send(services, new RecordEvents([new ProbeHappened(Guid.CreateVersion7(), DateTimeOffset.UtcNow)], FailAtTheEnd: false));
        var relay = services.GetServices<IHostedService>().OfType<OutboxRelay>().Single();
        var ct = TestContext.Current.CancellationToken;

        await relay.StartAsync(ct);
        try
        {
            var deadline = DateTime.UtcNow.AddSeconds(15);
            while (_inbox.FirstDeliveryCount == 0 && DateTime.UtcNow < deadline)
            {
                await Task.Delay(100, ct);
            }
        }
        finally
        {
            await relay.StopAsync(ct);
        }

        Assert.Equal(1, _inbox.FirstDeliveryCount);
    }

    // --- Événements synchrones (UC-073) ---

    [Fact]
    public async Task UC073_an_administrative_action_that_is_also_an_integration_event_is_published_and_journaled()
    {
        await Send(new RecordEvents([new ProbeAdministered(Start)], FailAtTheEnd: false));

        Assert.Equal("probe.administered", Assert.Single(await Messages()).Type);
        await using var scope = _services.CreateAsyncScope();
        var journaled = await scope.ServiceProvider.GetRequiredService<CvIaDbContext>().Database
            .SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM admin_audit_entries WHERE action = 'credits.adjusted'")
            .SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal(1, journaled);
    }

    [Fact]
    public async Task A_consumer_that_leaves_a_synchronous_event_unpublished_fails_and_leaves_no_trace()
    {
        var probeId = Guid.CreateVersion7();
        await Send(new RecordEvents([new ForgetfulHappened(probeId, Start)], FailAtTheEnd: false));

        await Relay().ProcessBatch(TestContext.Current.CancellationToken);

        Assert.Null(Assert.Single(await Messages()).ProcessedAt);
        Assert.Equal(0, await CountEffects(probeId));
    }

    // --- Mise en place ---

    private async Task<ServiceProvider> BuildServices(Dictionary<string, string?> settings, bool useFakeTime)
    {
        var connectionString = await postgres.CreateMigratedDatabase();
        settings["ConnectionStrings:CvIa"] = connectionString;
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        // L'hôte web le fournit toujours ; ici il sert aux validateurs d'options des tâches de fond (paiements).
        services.AddSingleton<IHostEnvironment>(new HostingEnvironment { EnvironmentName = "Test" });
        services.AddInfrastructure(configuration);
        if (useFakeTime)
        {
            services.AddSingleton<TimeProvider>(_time);
        }

        services.AddSingleton(_inbox);
        services.AddScoped<IIntegrationEventConsumer<ProbeHappened>, FirstConsumer>();
        services.AddScoped<IIntegrationEventConsumer<ProbeHappened>, SecondConsumer>();
        services.AddScoped<IIntegrationEventConsumer<ForgetfulHappened>, ForgetfulConsumer>();
        services.AddScoped<ICommandHandler<RecordEvents, Unit>, RecordEventsHandler>();
        services.AddScoped<ICommandHandler<ApplyProbe, Unit>, ApplyProbeHandler>();
        var provider = services.BuildServiceProvider();

        var types = provider.GetRequiredService<IntegrationEventTypes>();
        types.Add<ProbeHappened>("probe.happened").Add<LonelyHappened>("probe.lonely")
            .Add<ProbeAdministered>("probe.administered").Add<ForgetfulHappened>("probe.forgetful");

        await using var scope = provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<CvIaDbContext>().Database
            .ExecuteSqlRawAsync("CREATE TABLE probe_effects (probe_id uuid PRIMARY KEY)", TestContext.Current.CancellationToken);
        return provider;
    }

    private OutboxProcessor Relay() => _services.GetRequiredService<OutboxProcessor>();

    private Task Send<TCommand>(TCommand command)
        where TCommand : ICommand<Unit> => Send(_services, command);

    private static async Task Send<TCommand>(ServiceProvider services, TCommand command)
        where TCommand : ICommand<Unit>
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ICommandDispatcher>().Send(command, TestContext.Current.CancellationToken);
    }

    private async Task<Guid> RecordProbe()
    {
        var probeId = Guid.CreateVersion7();
        await Send(new RecordEvents([new ProbeHappened(probeId, Start)], FailAtTheEnd: false));
        return probeId;
    }

    private async Task<List<OutboxMessageRecord>> Messages()
    {
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<CvIaDbContext>().OutboxMessages
            .AsNoTracking().OrderBy(m => m.OccurredAt).ToListAsync(TestContext.Current.CancellationToken);
    }

    private async Task<int> CountEffects(Guid probeId)
    {
        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();
        return await db.Database.SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM probe_effects WHERE probe_id = {probeId}")
            .SingleAsync(TestContext.Current.CancellationToken);
    }

    private async Task InsertMessage(Guid id, DateTimeOffset? processedAt)
    {
        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();
        db.OutboxMessages.Add(new OutboxMessageRecord
        {
            Id = id,
            Type = "probe.lonely",
            Payload = "{}",
            OccurredAt = Start.AddDays(-10),
            NextAttemptAt = Start.AddDays(-10),
            ProcessedAt = processedAt,
        });
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private async Task InsertProcessedEvent(Guid eventId)
    {
        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();
        db.ProcessedEvents.Add(new ProcessedEventRecord { Consumer = "probe-first", EventId = eventId, ProcessedAt = Start });
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private async Task<List<Guid>> ProcessedEventIds()
    {
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<CvIaDbContext>().ProcessedEvents
            .AsNoTracking().Select(p => p.EventId).ToListAsync(TestContext.Current.CancellationToken);
    }

    // --- Événements, commandes et consommateurs d'exemple, propres à ce test ---

    private sealed record ProbeHappened(Guid ProbeId, DateTimeOffset OccurredAt) : IIntegrationEvent
    {
        public string Type => "probe.happened";
    }

    private sealed record LonelyHappened(DateTimeOffset OccurredAt) : IIntegrationEvent
    {
        public string Type => "probe.lonely";
    }

    private sealed record UnregisteredHappened(DateTimeOffset OccurredAt) : IIntegrationEvent
    {
        public string Type => "probe.unregistered";
    }

    private sealed record LocalOnlyHappened(DateTimeOffset OccurredAt) : IDomainEvent;

    private sealed record ProbeAdministered(DateTimeOffset OccurredAt) : IIntegrationEvent, IAdministrativeAction
    {
        public string Type => "probe.administered";

        public Guid? ActorId => null;

        public string Action => "credits.adjusted";

        public string TargetId => "probe";

        public IReadOnlyList<AuditedChange> Changes => [];

        public string? Reason => null;
    }

    private sealed record ForgetfulHappened(Guid ProbeId, DateTimeOffset OccurredAt) : IIntegrationEvent
    {
        public string Type => "probe.forgetful";
    }

    /// <summary>Écrit sans passer par le dispatcher et met un fait en attente que personne ne distribuera.</summary>
    private sealed class ForgetfulConsumer(CvIaDbContext db, DomainEventBuffer events) : IIntegrationEventConsumer<ForgetfulHappened>
    {
        public string Name => "probe-forgetful";

        public async Task Handle(ForgetfulHappened integrationEvent, CancellationToken cancellationToken)
        {
            await db.Database.ExecuteSqlAsync($"INSERT INTO probe_effects (probe_id) VALUES ({integrationEvent.ProbeId})", cancellationToken);
            events.Add(new LocalOnlyHappened(integrationEvent.OccurredAt));
        }
    }

    private sealed record Unit;

    private sealed record RecordEvents(IReadOnlyList<IDomainEvent> Events, bool FailAtTheEnd) : ICommand<Unit>;

    private sealed record ApplyProbe(Guid ProbeId) : ICommand<Unit>;

    private sealed class ProbeRefused() : BusinessRuleViolation("PROBE_REFUSED", "La sonde refuse l'action.");

    private sealed class RecordEventsHandler(OutboxWriter outbox) : ICommandHandler<RecordEvents, Unit>
    {
        public Task<Unit> Handle(RecordEvents command, CancellationToken cancellationToken)
        {
            outbox.Add(command.Events);
            return command.FailAtTheEnd ? throw new ProbeRefused() : Task.FromResult(new Unit());
        }
    }

    private sealed class ApplyProbeHandler(CvIaDbContext db) : ICommandHandler<ApplyProbe, Unit>
    {
        public async Task<Unit> Handle(ApplyProbe command, CancellationToken cancellationToken)
        {
            await db.Database.ExecuteSqlAsync($"INSERT INTO probe_effects (probe_id) VALUES ({command.ProbeId})", cancellationToken);
            return new Unit();
        }
    }

    private sealed class FirstConsumer(ProbeInbox inbox, ICommandDispatcher commands) : IIntegrationEventConsumer<ProbeHappened>
    {
        public string Name => "probe-first";

        public async Task Handle(ProbeHappened integrationEvent, CancellationToken cancellationToken)
        {
            inbox.RecordFirst(integrationEvent.ProbeId);
            await commands.Send(new ApplyProbe(integrationEvent.ProbeId), cancellationToken);
            if (inbox.DuringFirstDelivery is { } during)
            {
                await during(cancellationToken);
            }

            if (inbox.TakeFirstFailure())
            {
                throw new InvalidOperationException("Panne simulée du premier consommateur.");
            }
        }
    }

    private sealed class SecondConsumer(ProbeInbox inbox) : IIntegrationEventConsumer<ProbeHappened>
    {
        public string Name => "probe-second";

        public Task Handle(ProbeHappened integrationEvent, CancellationToken cancellationToken)
        {
            inbox.RecordSecond();
            return inbox.TakeSecondFailure() ? throw new InvalidOperationException("Panne simulée du second consommateur.") : Task.CompletedTask;
        }
    }

    private sealed class ProbeInbox
    {
        private readonly Lock _gate = new();
        private readonly List<Guid> _first = [];
        private int _second;

        public int FirstConsumerFailures { get; set; }
        public int SecondConsumerFailures { get; set; }
        public Func<CancellationToken, Task>? DuringFirstDelivery { get; set; }

        public int FirstDeliveryCount { get { lock (_gate) { return _first.Count; } } }
        public int SecondDeliveryCount { get { lock (_gate) { return _second; } } }
        public IReadOnlyList<Guid> FirstDeliveries { get { lock (_gate) { return [.. _first]; } } }

        public void RecordFirst(Guid probeId) { lock (_gate) { _first.Add(probeId); } }
        public void RecordSecond() { lock (_gate) { _second++; } }
        public bool TakeFirstFailure() { lock (_gate) { return FirstConsumerFailures-- > 0; } }
        public bool TakeSecondFailure() { lock (_gate) { return SecondConsumerFailures-- > 0; } }
    }
}