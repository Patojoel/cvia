namespace CvIa.Domain.Ai;

public interface IActivePromptVersionRepository
{
    /// <summary>La version choisie d'une famille, ou une famille sans choix.</summary>
    Task<ActivePromptVersion> Get(string family, CancellationToken cancellationToken);

    Task Save(ActivePromptVersion active, CancellationToken cancellationToken);
}