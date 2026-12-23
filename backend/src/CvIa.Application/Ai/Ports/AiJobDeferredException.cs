namespace CvIa.Application.Ai.Ports;

/// <summary>
/// La tâche attend une autre tâche du même compte (la lettre attend son CV adapté, UC-062) : elle reste en attente, sans échec ni
/// tentative comptée, et repasse au tour suivant.
/// </summary>
public sealed class AiJobDeferredException : Exception
{
    public AiJobDeferredException()
        : base("La tâche attend une autre tâche.")
    {
    }

    public AiJobDeferredException(string message)
        : base(message)
    {
    }

    public AiJobDeferredException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}