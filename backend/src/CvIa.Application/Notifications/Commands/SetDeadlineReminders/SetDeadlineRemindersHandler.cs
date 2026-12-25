using CvIa.Application.Shared;
using CvIa.Domain.Notifications;

namespace CvIa.Application.Notifications.Commands.SetDeadlineReminders;

public sealed class SetDeadlineRemindersHandler(IDeadlineReminders reminders, TimeProvider clock)
    : ICommandHandler<SetDeadlineRemindersCommand, SetDeadlineRemindersResponse>
{
    public async Task<SetDeadlineRemindersResponse> Handle(SetDeadlineRemindersCommand command, CancellationToken cancellationToken)
    {
        await reminders.Set(command.UserId, command.IsOn, clock.GetUtcNow(), cancellationToken);
        return new SetDeadlineRemindersResponse(command.IsOn);
    }
}