namespace CvIa.Domain.JobApplications;

/// <summary>UC-113 R2 : où en est une offre, de l'annonce à la réponse. Déduit, jamais stocké.</summary>
public static class OfferSteps
{
    public const string New = "new";
    public const string ToSend = "to_send";
    public const string Sent = "sent";
    public const string Answered = "answered";

    /// <summary><paramref name="stage"/> : celui de la candidature (<see cref="ApplicationStages"/>), ou <c>null</c> s'il n'y en a pas.</summary>
    public static string Of(string? stage, bool hasTailoredCv) => stage switch
    {
        null => hasTailoredCv ? ToSend : New,
        ApplicationStages.Sent => Sent,
        _ => Answered,
    };

    /// <summary>De la moins à la plus avancée.</summary>
    public static int RankOf(string step) => step switch
    {
        New => 0,
        ToSend => 1,
        Sent => 2,
        _ => 3,
    };
}

/// <summary>UC-113 R6 : les offres que le candidat a retirées de son tableau. Rien n'est supprimé : ni l'offre, ni le CV, ni la candidature.</summary>
public interface IHiddenOfferRepository
{
    /// <summary>Une offre trouvée, reçue d'une alerte ou donnée par ce compte.</summary>
    Task<bool> IsMine(Guid userId, Guid offerId, CancellationToken cancellationToken);

    /// <summary>Retirer deux fois ne change rien.</summary>
    Task Hide(Guid userId, Guid offerId, DateTimeOffset now, CancellationToken cancellationToken);
}