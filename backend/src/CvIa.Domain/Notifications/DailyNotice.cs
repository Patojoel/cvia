namespace CvIa.Domain.Notifications;

/// <summary>
/// Le tour du jour d'un compte est fait, avec ce qu'il y avait à dire. Écrit avant l'envoi : un message par jour au plus (ALERT-01), quitte à
/// en perdre un.
/// </summary>
public sealed record DailyNotice(Guid UserId, DateOnly Day, int Offers, int Deadlines, DateTimeOffset RecordedAt)
{
    /// <summary>UC-104 : une date limite se rappelle 2 jours avant.</summary>
    public const int DaysBeforeDeadline = 2;

    public bool SaysSomething => Offers > 0 || Deadlines > 0;
}

public interface IDailyNoticeRepository
{
    Task<bool> Exists(Guid userId, DateOnly day, CancellationToken cancellationToken);

    Task Add(DailyNotice notice, CancellationToken cancellationToken);
}

/// <summary>UC-104 : les rappels de date limite sont donnés à tous, sauf à ceux qui les ont coupés.</summary>
public interface IDeadlineReminders
{
    Task<bool> AreOn(Guid userId, CancellationToken cancellationToken);

    Task Set(Guid userId, bool isOn, DateTimeOffset now, CancellationToken cancellationToken);
}