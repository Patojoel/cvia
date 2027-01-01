using CvIa.Application.Ai;
using CvIa.Application.Ai.Commands.RecordAiCall;
using CvIa.Application.Ai.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CvIa.Infrastructure.Ai.Calls;

/// <summary>
/// Inscrit un appel dans une portée et une transaction à lui : le coût reste même si la tâche ou la requête échoue ensuite. Une panne
/// d'inscription est journalisée, jamais propagée.
/// </summary>
internal sealed partial class DispatchingAiCallLog(IServiceScopeFactory scopes, AiCallContext context, ILogger<DispatchingAiCallLog> logger)
    : IAiCallLog
{
    /// <summary>La réponse de l'IA attend cette inscription : base lente, mieux vaut un coût manquant qu'un candidat bloqué.</summary>
    private static readonly TimeSpan Longest = TimeSpan.FromSeconds(5);

    public async Task Record(AiCallResult call)
    {
        var caller = context.Current;
        using var limit = new CancellationTokenSource(Longest);
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            // Sans le jeton de la requête : l'appel a été fait, et payé.
            await scope.ServiceProvider.GetRequiredService<ICommandDispatcher>()
                .Send(new RecordAiCallCommand(caller?.UserId, caller?.JobId, call, caller?.CountryCode), limit.Token);
        }
#pragma warning disable CA1031 // Quelle que soit la panne, ne pas faire refaire un appel payé.
        catch (Exception error)
#pragma warning restore CA1031
        {
            LogNotRecorded(logger, call.Action, error.GetType().Name);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Coût d'un appel IA non inscrit ({Action}, {ErrorType})")]
    private static partial void LogNotRecorded(ILogger logger, string action, string errorType);
}