using CvIa.Application.Shared;

using Microsoft.Extensions.DependencyInjection;

namespace CvIa.Infrastructure.Shared;

/// <summary>Exécute une lecture : résout son handler et l'appelle, sans transaction.</summary>
internal sealed class QueryDispatcher(IServiceProvider handlers) : IQueryDispatcher
{
    public Task<TReadModel> Send<TReadModel>(IQuery<TReadModel> query, CancellationToken cancellationToken) =>
        HandlerFor(query).Handle(query, handlers, cancellationToken);

    private static IHandlerCall<TReadModel> HandlerFor<TReadModel>(IQuery<TReadModel> query)
    {
        var callType = typeof(HandlerCall<,>).MakeGenericType(query.GetType(), typeof(TReadModel));
        return (IHandlerCall<TReadModel>)Activator.CreateInstance(callType)!;
    }

    private interface IHandlerCall<TReadModel>
    {
        Task<TReadModel> Handle(IQuery<TReadModel> query, IServiceProvider handlers, CancellationToken cancellationToken);
    }

    private sealed class HandlerCall<TQuery, TReadModel> : IHandlerCall<TReadModel>
        where TQuery : IQuery<TReadModel>
    {
        public Task<TReadModel> Handle(IQuery<TReadModel> query, IServiceProvider handlers, CancellationToken cancellationToken) =>
            handlers.GetRequiredService<IQueryHandler<TQuery, TReadModel>>().Handle((TQuery)query, cancellationToken);
    }
}