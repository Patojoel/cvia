using CvIa.Application.Shared;
using CvIa.Domain.Notifications;

namespace CvIa.Application.Notifications.Commands.RecordDailyNotice;

public sealed class RecordDailyNoticeHandler(IDailyNoticeRepository notices, TimeProvider clock)
    : ICommandHandler<RecordDailyNoticeCommand, RecordDailyNoticeResponse>
{
    public async Task<RecordDailyNoticeResponse> Handle(RecordDailyNoticeCommand command, CancellationToken cancellationToken)
    {
        var notice = new DailyNotice(command.UserId, command.Day, command.Offers, command.Deadlines, clock.GetUtcNow());
        await notices.Add(notice, cancellationToken);
        return new RecordDailyNoticeResponse(notice.SaysSomething);
    }
}