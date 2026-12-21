using System.Text.Json;

namespace CvIa.Infrastructure.Shared.Outbox;

internal static class OutboxJson
{
    public static readonly JsonSerializerOptions Options = new();
}