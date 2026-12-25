using CvIa.Application.Ai;
using CvIa.Application.Ai.Ports;
using CvIa.Domain.Ai;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CvIa.Infrastructure.Ai.Calls;

/// <summary>Lit les versions choisies dans une portée à part : les adapters du modèle sont des singletons.</summary>
internal sealed class ActivePrompts(IServiceScopeFactory scopes, IEnumerable<PromptFamily> registered, AiCallContext context) : IActivePrompts
{
    public async Task<PromptVersion> For(string family, CancellationToken cancellationToken)
    {
        var delivered = PromptFamilies.Find(registered, family) ?? throw new InvalidOperationException($"Aucune consigne livrée pour {family}.");
        if (context.Current?.Prompts?.GetValueOrDefault(family) is { } pinned)
        {
            return delivered.Effective(pinned);
        }

        await using var scope = scopes.CreateAsyncScope();
        var chosen = await scope.ServiceProvider.GetRequiredService<CvIaDbContext>().ActivePromptVersions.AsNoTracking()
            .Where(p => p.Prompt == family)
            .Select(p => p.ActiveVersion)
            .SingleOrDefaultAsync(cancellationToken);
        return delivered.Effective(chosen);
    }

    public async Task<IReadOnlyDictionary<string, string>> Snapshot(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var chosen = await scope.ServiceProvider.GetRequiredService<CvIaDbContext>().ActivePromptVersions.AsNoTracking()
            .ToDictionaryAsync(p => p.Prompt, p => p.ActiveVersion, cancellationToken);
        return PromptFamilies.All(registered).ToDictionary(f => f.Name, f => f.Effective(chosen.GetValueOrDefault(f.Name)).Name);
    }
}