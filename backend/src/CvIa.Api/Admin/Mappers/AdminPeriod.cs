namespace CvIa.Api.Admin.Mappers;

/// <summary>La période d'une lecture d'administration : début compris, fin exclue, 366 jours au plus.</summary>
internal static class AdminPeriod
{
    private static readonly TimeSpan Longest = TimeSpan.FromDays(366);

    public static (DateTimeOffset From, DateTimeOffset To)? Read(DateTimeOffset? from, DateTimeOffset? to) =>
        from is { } start && to is { } end && start < end && end - start <= Longest
            // PostgreSQL ne reçoit que des instants UTC.
            ? (start.ToUniversalTime(), end.ToUniversalTime())
            : null;
}