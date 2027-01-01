using CvIa.Application.JobAlerts.Queries.ListMyJobAlerts;

namespace CvIa.Application.Notifications.Ports;

/// <summary><see cref="Language"/> : fr ou en, la langue du compte. <see cref="Others"/> : les autres offres des alertes et leur prix.</summary>
public sealed record NoticeEmail(
    string Address, string Language, IReadOnlyList<AlertOfferReadModel> Offers, IReadOnlyList<DeadlineOffer> Deadlines, string Link,
    AlertOthers Others)
{
    /// <summary>L'adresse du candidat ne s'écrit dans aucun log.</summary>
    public override string ToString() => nameof(NoticeEmail);
}

public interface INoticeMailer
{
    /// <summary>Faux si le serveur d'e-mails n'a pas pris le message.</summary>
    Task<bool> Send(NoticeEmail email, CancellationToken cancellationToken);
}

/// <summary>L'adresse publique de l'écran des alertes, jamais celle d'une requête.</summary>
public interface INoticeLinks
{
    string Alerts { get; }
}