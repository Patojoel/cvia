using System.Buffers.Text;
using System.Globalization;
using System.Text;

namespace CvIa.Application.Admin.Queries.ListAdminAuditEntries;

/// <summary>La dernière ligne d'une page, rendue au client sous une forme opaque.</summary>
public sealed record AuditEntriesCursor(DateTimeOffset OccurredAt, Guid Id)
{
    private const int MaxTextLength = 100;

    public string Encode() => Base64Url.EncodeToString(Encoding.ASCII.GetBytes(
        string.Create(CultureInfo.InvariantCulture, $"{OccurredAt.UtcTicks}.{Id:N}")));

    public static bool TryDecode(string? text, out AuditEntriesCursor? cursor)
    {
        cursor = null;
        if (text is null or { Length: 0 or > MaxTextLength } || !Base64Url.IsValid(text))
        {
            return false;
        }

        var parts = Encoding.ASCII.GetString(Base64Url.DecodeFromChars(text)).Split('.');
        if (parts.Length != 2
            || !long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var ticks)
            || ticks > DateTimeOffset.MaxValue.UtcTicks
            || !Guid.TryParseExact(parts[1], "N", out var id))
        {
            return false;
        }

        cursor = new AuditEntriesCursor(new DateTimeOffset(ticks, TimeSpan.Zero), id);
        return true;
    }
}