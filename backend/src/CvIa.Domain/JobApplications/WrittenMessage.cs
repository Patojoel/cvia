using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.Shared;

namespace CvIa.Domain.JobApplications;

/// <summary>
/// UC-098 : un message de candidature écrit par une tâche IA (<see cref="JobId"/>) pour une offre et un canal. Une nouvelle demande est un
/// nouveau message ; le plus récent est celui qu'on propose. Son id vient du front, son statut se déduit de la tâche.
/// </summary>
public sealed class WrittenMessage : AggregateRoot
{
    private WrittenMessage(Guid id, Guid userId, Guid offerId, ApplicationChannel channel, Guid jobId, ApplicationMessage? message, bool isNew)
        : base(id)
    {
        UserId = userId;
        OfferId = offerId;
        Channel = channel;
        JobId = jobId;
        Message = message;
        IsNewMessage = isNew;
    }

    public Guid UserId { get; }

    public Guid OfferId { get; }

    public ApplicationChannel Channel { get; }

    public Guid JobId { get; }

    /// <summary><c>null</c> tant que la tâche n'a pas abouti.</summary>
    public ApplicationMessage? Message { get; private set; }

    /// <summary>Vrai si le message reste à insérer.</summary>
    public bool IsNewMessage { get; }

    public static WrittenMessage Request(Guid id, Guid userId, Guid offerId, ApplicationChannel channel, Guid jobId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(offerId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(jobId, Guid.Empty);
        return new WrittenMessage(id, userId, offerId, channel, jobId, message: null, isNew: true);
    }

    public static WrittenMessage Restore(Guid id, Guid userId, Guid offerId, ApplicationChannel channel, Guid jobId, ApplicationMessage? message) =>
        new(id, userId, offerId, channel, jobId, message, isNew: false);

    /// <summary>La tâche a écrit le message, déjà vérifié (<see cref="WrittenMessageRules.Check"/>).</summary>
    public void Fill(ApplicationMessage message) => Message = message;
}

/// <summary>UC-098 : prix, longueurs et contrôle anti-invention d'un message écrit par l'assistant.</summary>
public static class WrittenMessageRules
{
    /// <summary>R1.</summary>
    public const int Credits = 1;

    private const int MinEmail = 150;
    private const int MaxEmail = 2_500;
    private const int MinWhatsApp = 40;
    private const int MaxWhatsApp = 700;

    /// <summary>
    /// R2, R3 : un e-mail a son objet et sa signature (composés ici, jamais par l'assistant) ; WhatsApp tient en quelques phrases. Un nombre ou un
    /// nom absent du CV et de l'offre, un lien ou une adresse : sortie refusée (nouvelle tentative, puis remboursement).
    /// </summary>
    public static ApplicationMessage Check(ApplicationChannel channel, string subject, string body, WrittenMessageFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var isEmail = channel == ApplicationChannel.Email;
        var written = ApplicationRules.Lines(body);
        var (min, max) = isEmail ? (MinEmail, MaxEmail) : (MinWhatsApp, MaxWhatsApp);
        if (written.Length < min || written.Length > max || !IsFaithful(written, facts))
        {
            throw new AiOutputRejected();
        }

        if (!isEmail)
        {
            return new ApplicationMessage("", written);
        }

        var title = ApplicationRules.OneLine(subject);
        var isUsable = title.Length is > 0 and <= ApplicationRules.MaxSubject && IsFaithful(title, facts);
        return new ApplicationMessage(isUsable ? title : ApplicationMessages.Subject(facts.Application), ApplicationMessages.WithSignature(written, facts.Application));
    }

    private static bool IsFaithful(string text, WrittenMessageFacts facts) => EmployerTexts.IsFaithful(text, facts.Cv, facts.Offer);
}

/// <summary>
/// Ce qu'un message peut citer : <see cref="Cv"/>, les faits du candidat ; <see cref="Offer"/>, ce qu'il reprend de l'annonce ;
/// <see cref="Application"/>, de quoi composer l'objet et la signature.
/// </summary>
public sealed record WrittenMessageFacts(string Cv, OfferMention Offer, ApplicationFacts Application);

/// <summary>Écriture des messages. Un message d'un autre compte est introuvable.</summary>
public interface IWrittenMessageRepository
{
    Task<WrittenMessage?> FindOfOwner(Guid userId, Guid id, CancellationToken cancellationToken);

    Task Save(WrittenMessage message, CancellationToken cancellationToken);

    /// <summary>UC-037 : tous les messages du compte.</summary>
    Task DeleteAll(Guid userId, CancellationToken cancellationToken);
}