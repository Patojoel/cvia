using CvIa.Application.Shared;

namespace CvIa.Application.Notifications.Commands.SetDeadlineReminders;

/// <summary>UC-104 : couper ou remettre les rappels de date limite.</summary>
public sealed record SetDeadlineRemindersCommand(Guid UserId, bool IsOn) : ICommand<SetDeadlineRemindersResponse>;