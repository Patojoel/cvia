using CvIa.Application.Shared;

namespace CvIa.Application.Notifications.Queries.GetMyNotifications;

public sealed record GetMyNotificationsQuery(Guid UserId) : IQuery<NotificationsReadModel>;