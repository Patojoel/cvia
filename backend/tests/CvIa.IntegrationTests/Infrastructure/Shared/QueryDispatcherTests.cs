using CvIa.Application.Shared;
using CvIa.Infrastructure.Shared;

using Microsoft.Extensions.DependencyInjection;

namespace CvIa.IntegrationTests.Infrastructure.Shared;

public sealed class QueryDispatcherTests
{
    [Fact]
    public async Task Returns_the_read_model_built_by_the_handler()
    {
        using var services = new ServiceCollection()
            .AddScoped<IQueryHandler<GetGreeting, Greeting>, GetGreetingHandler>()
            .BuildServiceProvider();
        var dispatcher = new QueryDispatcher(services);

        var greeting = await dispatcher.Send(new GetGreeting("Awa"), TestContext.Current.CancellationToken);

        Assert.Equal(new Greeting("Bonjour Awa"), greeting);
    }

    [Fact]
    public async Task Lets_the_handler_error_through_unchanged()
    {
        using var services = new ServiceCollection()
            .AddScoped<IQueryHandler<GetGreeting, Greeting>, FailingGreetingHandler>()
            .BuildServiceProvider();
        var dispatcher = new QueryDispatcher(services);

        await Assert.ThrowsAsync<ArgumentException>(
            () => dispatcher.Send(new GetGreeting("Awa"), TestContext.Current.CancellationToken));
    }

    private sealed record GetGreeting(string Name) : IQuery<Greeting>;

    private sealed record Greeting(string Text);

    private sealed class GetGreetingHandler : IQueryHandler<GetGreeting, Greeting>
    {
        public Task<Greeting> Handle(GetGreeting query, CancellationToken cancellationToken) =>
            Task.FromResult(new Greeting($"Bonjour {query.Name}"));
    }

    private sealed class FailingGreetingHandler : IQueryHandler<GetGreeting, Greeting>
    {
        public Task<Greeting> Handle(GetGreeting query, CancellationToken cancellationToken) =>
            throw new ArgumentException("boom");
    }
}