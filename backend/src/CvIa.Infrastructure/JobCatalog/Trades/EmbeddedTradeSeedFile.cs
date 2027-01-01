using System.Text.Json;

using CvIa.Application.JobCatalog.Ports;
using CvIa.Domain.JobCatalog;

namespace CvIa.Infrastructure.JobCatalog.Trades;

/// <summary><c>trades.json</c>, livré dans l'assemblage (voir <c>trades-source.md</c>).</summary>
internal sealed class EmbeddedTradeSeedFile : ITradeSeedFile
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public IReadOnlyList<TradeSeed> Read()
    {
        using var stream = typeof(EmbeddedTradeSeedFile).Assembly
            .GetManifestResourceStream("CvIa.Infrastructure.JobCatalog.Trades.trades.json")!;
        return [.. JsonSerializer.Deserialize<List<Row>>(stream, Options)!.Select(row => new TradeSeed(row.Code, row.Fr, row.En, row.Names))];
    }

    private sealed record Row(string Code, string Fr, string En, List<string> Names);
}