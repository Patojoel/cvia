using System.Security.Cryptography;
using System.Text;

using CvIa.Application.JobCatalog.Commands.CompleteSourceReading;
using CvIa.Application.JobCatalog.Commands.DiscardRefusingSource;
using CvIa.Application.JobCatalog.Commands.OpenSourceReading;
using CvIa.Application.JobCatalog.Commands.SaveSourceList;
using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Night;

/// <summary>UC-120, phase 1 : la liste d'une source. Déjà écrite cette nuit, elle n'est pas relue.</summary>
public sealed class NightSourceListing(
    IEnumerable<ISourceListReader> readers,
    INightWork work,
    ISiteCourtesy courtesy,
    ICommandDispatcher commands,
    IIdGenerator ids)
{
    private const int Batch = 50;
    private const int MaxUrl = 1_000;

    /// <returns>Pourquoi la source est finie pour cette nuit (un code), sinon <c>null</c>.</returns>
    public async Task<string?> Run(
        NightRun run, NightSource source, Func<CancellationToken, Task<bool>> mayRead, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(source);
        var reading = await run.Write(commands, new OpenSourceReadingCommand(source.Id, run.Night));
        if (reading.IsCompleted || reading.IsListed)
        {
            return null;
        }

        courtesy.AtNight(mayRead);
        var listing = await Read(source, cancellationToken);
        var links = Allowed(listing.Links, cancellationToken);
        var empty = listing.Failure is null && listing.Links.Count == 0;
        // Zéro annonce sur une source qui en donnait : le site a sans doute changé (UC-120 R13).
        var failure = listing.Failure
            // robots.txt interdit toutes les annonces : le site refuse. Quelques-unes seulement : elles sont laissées de côté.
            ?? (!empty && links.Count == 0 ? NightStops.RobotsForbidden : null)
            ?? (empty && await work.FirstSeenOn(source.Id, cancellationToken) is not null ? "empty" : null);
        if (failure is not null)
        {
            await End(run, reading.ReadingId, source.Id, failure);
            return failure;
        }

        List<ListedPage> pages = [.. links.Where(link => link.Length <= MaxUrl).Select(link => Page(link, listing))];
        for (var from = 0; from == 0 || from < pages.Count; from += Batch)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var batch = pages.GetRange(from, Math.Min(Batch, pages.Count - from));
            var total = from + Batch >= pages.Count ? pages.Count : (int?)null;
            await run.Write(commands, new SaveSourceListCommand(reading.ReadingId, source.Id, run.Night, batch, total));
        }

        return null;
    }

    private List<string> Allowed(IReadOnlyList<string> links, CancellationToken cancellationToken)
    {
        var allowed = new List<string>(links.Count);
        foreach (var link in links)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!courtesy.IsForbidden(link))
            {
                allowed.Add(link);
            }
        }

        return allowed;
    }

    private async Task<SourceListing> Read(NightSource source, CancellationToken cancellationToken)
    {
        var reader = readers.SingleOrDefault(r => r.Mode == source.Mode);
        return reader is null
            ? new SourceListing([], "platform_unknown")
            : await reader.Read(
                new SourceListRequest(source.ListUrl, source.Platform, source.LinkFilter, source.RequestBody), cancellationToken);
    }

    // Un refus du site écarte la source aussitôt ; une source arrêtée est coupée ; le reste est un échec de la nuit.
    private async Task End(NightRun run, Guid readingId, Guid sourceId, string failure)
    {
        if (NightStops.IsRefusal(failure))
        {
            await run.Write(commands, new DiscardRefusingSourceCommand(sourceId, failure));
        }

        await run.Write(
            commands, new CompleteSourceReadingCommand(readingId, sourceId, run.Night, NightStops.OutcomeOf(failure), failure));
    }

    private ListedPage Page(string link, SourceListing listing)
    {
        var mark = listing.Marks?.GetValueOrDefault(link);
        var said = FormattableString.Invariant($"{mark?.Text}|{mark?.ListedOn:yyyy-MM-dd}");
        return new ListedPage(
            ids.NewId(), link, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(said))), mark?.ListedOn);
    }
}