using CvIa.Application.Ai.Ports;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;

namespace CvIa.Infrastructure.Ai.Calls;

/// <summary>
/// Rapporte les appels d'un double scénarisé (Development et Test) comme ceux d'un vrai modèle : modèle <c>scripted</c> et un nombre de
/// jetons fixe, pour que le tableau des coûts ait des données de démo. Jamais branché en production.
/// </summary>
internal static class ScriptedCalls
{
    public const string Model = "scripted";

    public const long InputTokens = 1000;

    public const long OutputTokens = 200;

    public static async Task<T> Report<T>(
        IAiCallLog calls, IActivePrompts prompts, string action, string family, Func<Task<T>> call, CancellationToken cancellationToken)
    {
        var version = await prompts.For(family, cancellationToken);
        var outcome = AiCallOutcomes.Succeeded;
        try
        {
            return await call();
        }
        catch (AiUnavailable)
        {
            outcome = AiCallOutcomes.ProviderFailed;
            throw;
        }
        catch (AiOutputRejected)
        {
            outcome = AiCallOutcomes.OutputRejected;
            throw;
        }
        finally
        {
            await calls.Record(new AiCallResult(action, Model, version.Name, outcome, InputTokens, OutputTokens));
        }
    }
}