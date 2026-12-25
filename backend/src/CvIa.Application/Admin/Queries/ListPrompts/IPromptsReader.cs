namespace CvIa.Application.Admin.Queries.ListPrompts;

/// <summary>La version choisie d'une famille.</summary>
public sealed record ChosenPrompt(string Prompt, string ActiveVersion, int Version);

public interface IPromptsReader
{
    Task<IReadOnlyList<ChosenPrompt>> Chosen(CancellationToken cancellationToken);

    /// <summary>Les appels depuis une date, par version ; une version sans appel est absente.</summary>
    Task<IReadOnlyList<PromptVersionRow>> Usage(DateTimeOffset since, CancellationToken cancellationToken);
}