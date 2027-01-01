using System.Diagnostics;

using CvIa.Application.Shared;
using CvIa.Domain.Shared.Errors;
using CvIa.Infrastructure.Shared.DomainEvents;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Npgsql;

namespace CvIa.Infrastructure.Shared.Persistence;

/// <summary>
/// La seule porte d'entrée des écritures : une commande = une transaction = un seul SaveChanges.
/// La commande la plus externe distribue les événements synchrones à leurs abonnés avant d'écrire.
/// Journalise le nom de la commande, sa durée et son résultat, jamais son contenu.
/// </summary>
internal sealed partial class TransactionalCommandDispatcher(
    DbContext db,
    IServiceProvider handlers,
    DomainEventBuffer events,
    ILogger<TransactionalCommandDispatcher> logger) : ICommandDispatcher
{
    private static readonly TimeSpan CommitTimeout = TimeSpan.FromSeconds(30);

    // Une instance par portée : vrai tant qu'une commande externe collecte les événements de ses commandes imbriquées.
    private bool _isCollecting;

    public async Task<TResponse> Send<TResponse>(ICommand<TResponse> command, CancellationToken cancellationToken)
    {
        var commandName = command.GetType().Name;
        var start = Stopwatch.GetTimestamp();
        try
        {
            var response = await ExecuteRetrying(command, cancellationToken);
            var elapsedMs = ElapsedMs(start);
            LogSucceeded(logger, commandName, elapsedMs);
            return response;
        }
        catch (DomainError error)
        {
            var elapsedMs = ElapsedMs(start);
            LogRefused(logger, commandName, error.Code, elapsedMs);
            throw;
        }
        catch (Exception error)
        {
            var elapsedMs = ElapsedMs(start);
            var errorType = error.GetType().Name;
            LogFailed(logger, commandName, errorType, elapsedMs);
            throw;
        }
    }

    private async Task<TResponse> ExecuteRetrying<TResponse>(ICommand<TResponse> command, CancellationToken cancellationToken)
    {
        if (command is not IRetriedOnConcurrencyConflict)
        {
            return await Execute(command, cancellationToken);
        }

        try
        {
            return await Execute(command, cancellationToken);
        }
        catch (ConcurrencyConflictError)
        {
            return await Execute(command, cancellationToken);
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation } violation)
        {
            // La ligne dont celle-ci dépend a pu être supprimée entre la lecture et l'écriture : relue, la commande sait quoi en dire.
            // Une seconde fois, ce n'est plus une course : l'erreur sort telle quelle.
            LogParentGone(logger, violation.ConstraintName);
            return await Execute(command, cancellationToken);
        }
    }

    private async Task<TResponse> Execute<TResponse>(ICommand<TResponse> command, CancellationToken cancellationToken)
    {
        if (_isCollecting)
        {
            return await HandlerFor(command).Handle(command, handlers, cancellationToken);
        }

        // Une commande en étapes n'a pas de transaction à elle : chaque commande qu'elle envoie a la sienne. Elle n'écrit
        // donc rien et ne doit mettre aucun fait en attente.
        if (command is ICommandInSteps)
        {
            var stepped = await HandlerFor(command).Handle(command, handlers, cancellationToken);
            events.EnsureEmpty();
            return stepped;
        }

        // Transaction ouverte par l'appelant (relais d'outbox) : il écrit et valide, mais les abonnés passent ici.
        if (db.Database.CurrentTransaction is not null)
        {
            return await Collecting(async () =>
            {
                var response = await HandlerFor(command).Handle(command, handlers, cancellationToken);
                await events.Publish(handlers, cancellationToken);
                return response;
            });
        }

        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(() => Collecting(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

            TResponse response;
            try
            {
                response = await HandlerFor(command).Handle(command, handlers, cancellationToken);
            }
            catch (DomainError error) when (error is IRecordedRefusal)
            {
                await SaveAndCommit(transaction);
                throw;
            }

            await SaveAndCommit(transaction);
            return response;
        }));
    }

    private async Task<TResponse> Collecting<TResponse>(Func<Task<TResponse>> work)
    {
        // Un fait mis en attente hors d'une commande ne serait jamais distribué.
        events.EnsureEmpty();
        _isCollecting = true;
        try
        {
            return await work();
        }
        finally
        {
            _isCollecting = false;

            // Ce qu'un essai laisse (échec, nouvel essai) ne sera jamais écrit.
            events.Clear();
        }
    }

    // Une fois le handler terminé, ses effets au-dehors ont eu lieu (SMS parti, refus à garder) : l'écriture ne dépend plus
    // de la connexion du client. Seule une limite de temps côté serveur la borne.
    private async Task SaveAndCommit(IDbContextTransaction transaction)
    {
        using var timeout = new CancellationTokenSource(CommitTimeout);
        var cancellationToken = timeout.Token;
        await events.Publish(handlers, cancellationToken);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyConflictError();
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } violation)
        {
            throw UniqueViolations.ErrorFor(violation.ConstraintName);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    private static long ElapsedMs(long start) => (long)Stopwatch.GetElapsedTime(start).TotalMilliseconds;

    [LoggerMessage(Level = LogLevel.Information, Message = "Commande {Command} réussie en {ElapsedMs} ms")]
    private static partial void LogSucceeded(ILogger logger, string command, long elapsedMs);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Commande {Command} refusée ({ErrorCode}) en {ElapsedMs} ms")]
    private static partial void LogRefused(ILogger logger, string command, string errorCode, long elapsedMs);

    [LoggerMessage(Level = LogLevel.Error, Message = "Commande {Command} en échec ({ErrorType}) après {ElapsedMs} ms")]
    private static partial void LogFailed(ILogger logger, string command, string errorType, long elapsedMs);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Une ligne parente a disparu pendant l'écriture ({Constraint})")]
    private static partial void LogParentGone(ILogger logger, string? constraint);

    private static IHandlerCall<TResponse> HandlerFor<TResponse>(ICommand<TResponse> command)
    {
        var callType = typeof(HandlerCall<,>).MakeGenericType(command.GetType(), typeof(TResponse));
        return (IHandlerCall<TResponse>)Activator.CreateInstance(callType)!;
    }

    private interface IHandlerCall<TResponse>
    {
        Task<TResponse> Handle(ICommand<TResponse> command, IServiceProvider handlers, CancellationToken cancellationToken);
    }

    private sealed class HandlerCall<TCommand, TResponse> : IHandlerCall<TResponse>
        where TCommand : ICommand<TResponse>
    {
        public Task<TResponse> Handle(ICommand<TResponse> command, IServiceProvider handlers, CancellationToken cancellationToken) =>
            handlers.GetRequiredService<ICommandHandler<TCommand, TResponse>>().Handle((TCommand)command, cancellationToken);
    }
}