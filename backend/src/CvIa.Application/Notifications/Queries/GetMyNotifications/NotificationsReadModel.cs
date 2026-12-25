using CvIa.Application.Notifications.Ports;

namespace CvIa.Application.Notifications.Queries.GetMyNotifications;

/// <summary>
/// Comment ce compte est prévenu, une fois par jour au plus : sur ses appareils (<see cref="HasPush"/>), sinon par e-mail si l'adresse est
/// vérifiée. <see cref="PushPublicKey"/> vide : les notifications ne sont pas branchées. <see cref="Deadlines"/> : les offres à envoyer
/// d'ici 2 jours, à montrer même si les rappels sont coupés.
/// </summary>
public sealed record NotificationsReadModel(
    string? PushPublicKey, bool HasPush, bool EmailVerified, bool RemindsDeadlines, IReadOnlyList<DeadlineOffer> Deadlines);