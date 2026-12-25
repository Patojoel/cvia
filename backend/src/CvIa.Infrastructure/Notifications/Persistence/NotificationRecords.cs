namespace CvIa.Infrastructure.Notifications.Persistence;

/// <summary>Un navigateur prévenu ; <c>endpoint</c> est un secret.</summary>
internal sealed class PushSubscriptionRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Endpoint { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>Le tour du jour d'un compte, inséré une fois avant l'envoi.</summary>
internal sealed class DailyNoticeRecord
{
    public Guid UserId { get; set; }
    public DateOnly Day { get; set; }
    public int Offers { get; set; }
    public int Deadlines { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
}

/// <summary>La présence de la ligne coupe les rappels de date limite (UC-104).</summary>
internal sealed class DeadlineReminderOptoutRecord
{
    public Guid UserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}