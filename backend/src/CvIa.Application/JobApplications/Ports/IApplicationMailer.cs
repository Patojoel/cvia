namespace CvIa.Application.JobApplications.Ports;

/// <summary>
/// UC-090 : remet la candidature au serveur d'envoi, à un seul destinataire. Lève <c>ApplicationNotSent</c> seulement si l'e-mail n'est pas
/// parti, c'est certain ; toute autre exception laisse un doute.
/// </summary>
public interface IApplicationMailer
{
    Task Send(ApplicationMail mail, CancellationToken cancellationToken);
}

/// <summary>L'e-mail d'une candidature. La réponse de l'employeur arrive à <paramref name="ReplyTo"/>, l'adresse vérifiée du candidat.</summary>
public sealed record ApplicationMail(
    string SenderName, string ReplyTo, string To, string Subject, string Body, bool IsEnglish, IReadOnlyList<ApplicationAttachment> Attachments)
{
    // Adresses et message sont des données personnelles : ils ne sortent pas dans un journal.
    public override string ToString() => nameof(ApplicationMail);
}

public sealed record ApplicationAttachment(string FileName, string ContentType, byte[] Content);