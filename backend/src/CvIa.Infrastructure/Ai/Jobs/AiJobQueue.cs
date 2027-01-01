namespace CvIa.Infrastructure.Ai.Jobs;

/// <summary>Une file par boucle du worker : une tâche longue ne retarde que les siennes.</summary>
internal enum AiJobQueue
{
    Usual,

    /// <summary><see cref="CvIa.Domain.Ai.AiJobKinds.Slow"/>.</summary>
    Slow,

    /// <summary>L'essai d'une source, qu'un site lent peut retenir des minutes : une tâche à la fois.</summary>
    Trial,
}