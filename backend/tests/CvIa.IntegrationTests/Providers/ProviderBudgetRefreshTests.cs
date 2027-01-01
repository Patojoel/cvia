using System.Threading.Channels;

using CvIa.Application.JobSearches.Commands.KeepProviderBudget;
using CvIa.Application.JobSearches.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.JobSearches;
using CvIa.Infrastructure.JobSearches;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace CvIa.IntegrationTests.Providers;

/// <summary>UC-121 R10 : quand le budget est relu, sans réseau ni base.</summary>
public sealed class ProviderBudgetRefreshTests
{
    [Fact]
    public async Task Without_a_reading_it_tries_again_after_a_minute_then_once_an_hour()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var clock = new WatchedTime(new DateTimeOffset(2026, 12, 30, 9, 0, 0, TimeSpan.Zero));
        var fake = new Fake(clock);
        await using var services = new ServiceCollection()
            .AddSingleton<ICommandDispatcher>(fake)
            .AddSingleton<IProviderBudgetRepository>(fake)
            .BuildServiceProvider();
        using var refresh = new ProviderBudgetRefresh(
            fake, services.GetRequiredService<IServiceScopeFactory>(), clock, NullLogger<ProviderBudgetRefresh>.Instance);

        await refresh.StartAsync(cancellationToken);
        Assert.Equal(TimeSpan.FromMinutes(1), await NextWait());

        fake.IsDown = false;
        clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(TimeSpan.FromHours(1), await NextWait());
        Assert.Equal(2, fake.Reads);

        // Une panne ensuite : la lecture gardée reste valable, l'essai reste horaire.
        fake.IsDown = true;
        clock.Advance(TimeSpan.FromHours(1));
        Assert.Equal(TimeSpan.FromHours(1), await NextWait());

        await refresh.StopAsync(cancellationToken);

        async Task<TimeSpan> NextWait() =>
            await clock.Waits.Reader.ReadAsync(cancellationToken).AsTask().WaitAsync(TimeSpan.FromSeconds(5), cancellationToken);
    }

    private sealed class WatchedTime(DateTimeOffset start) : FakeTimeProvider(start)
    {
        public Channel<TimeSpan> Waits { get; } = Channel.CreateUnbounded<TimeSpan>();

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = base.CreateTimer(callback, state, dueTime, period);
            Waits.Writer.TryWrite(dueTime);
            return timer;
        }
    }

    private sealed class Fake(TimeProvider clock) : IProviderUsage, ICommandDispatcher, IProviderBudgetRepository
    {
        private ProviderBudget? _kept;

        public bool IsDown { get; set; } = true;

        public int Reads { get; private set; }

        public ProviderAllowance? Allowance => ProviderAllowance.Of(5, 0.15m);

        public Task<ProviderUsage?> Read(CancellationToken cancellationToken)
        {
            Reads++;
            return Task.FromResult(IsDown ? null : new ProviderUsage(5, 0, clock.GetUtcNow().AddDays(20)));
        }

        public async Task<TResponse> Send<TResponse>(ICommand<TResponse> command, CancellationToken cancellationToken) =>
            (TResponse)(object)await new KeepProviderBudgetHandler(this).Handle((KeepProviderBudgetCommand)(object)command, cancellationToken);

        public Task<ProviderBudget?> Find(string provider, CancellationToken cancellationToken) => Task.FromResult(_kept);

        public Task<ProviderBudget?> Lock(string provider, CancellationToken cancellationToken) => Task.FromResult(_kept);

        public Task<int> CountSearchesSince(DateTimeOffset since, DateTimeOffset pendingSince, CancellationToken cancellationToken) => Task.FromResult(0);

        public Task Save(ProviderBudget budget, CancellationToken cancellationToken)
        {
            _kept = budget;
            return Task.CompletedTask;
        }
    }
}