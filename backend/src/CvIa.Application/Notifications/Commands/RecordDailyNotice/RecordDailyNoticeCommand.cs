using CvIa.Application.Shared;

namespace CvIa.Application.Notifications.Commands.RecordDailyNotice;

/// <summary>Un seul par compte et par jour : deux tours en même temps, le second est refusé (409) et n'envoie rien.</summary>
public sealed record RecordDailyNoticeCommand(Guid UserId, DateOnly Day, int Offers, int Deadlines) : ICommand<RecordDailyNoticeResponse>;