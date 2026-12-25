using CvIa.Application.Ai;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;

namespace CvIa.Application.Admin.Queries.ListPrompts;

public sealed class ListPromptsHandler(IPromptsReader reader, IEnumerable<PromptFamily> families, TimeProvider clock)
    : IQueryHandler<ListPromptsQuery, PromptsReadModel>
{
    private static readonly TimeSpan Window = TimeSpan.FromDays(30);

    public async Task<PromptsReadModel> Handle(ListPromptsQuery query, CancellationToken cancellationToken)
    {
        var chosen = (await reader.Chosen(cancellationToken)).ToDictionary(p => p.Prompt);
        var usage = (await reader.Usage(clock.GetUtcNow() - Window, cancellationToken)).ToDictionary(v => v.Name);
        return new PromptsReadModel([.. PromptFamilies.All(families).Select(family =>
        {
            var current = chosen.GetValueOrDefault(family.Name);
            return new PromptRow(
                family.Name, family.Effective(current?.ActiveVersion).Name, current?.Version ?? 0,
                [.. family.Versions.Select(v => usage.GetValueOrDefault(v.Name) ?? new PromptVersionRow(v.Name, 0, 0, 0, 0, 0))]);
        })]);
    }
}