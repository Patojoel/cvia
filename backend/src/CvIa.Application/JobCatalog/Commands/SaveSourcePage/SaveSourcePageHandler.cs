using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Commands.SaveSourcePage;

public sealed class SaveSourcePageHandler(
    ISourceReadingRepository readings, ICatalogPostingRepository postings, ITradeNames tradeNames, IIdGenerator ids)
    : ICommandHandler<SaveSourcePageCommand, SaveSourcePageResponse>
{
    public async Task<SaveSourcePageResponse> Handle(SaveSourcePageCommand command, CancellationToken cancellationToken)
    {
        // Écartée pendant la lecture : ce qui vient d'être lu ne rentre pas (UC-119 R13).
        if (!await readings.HoldPage(command.PageId, cancellationToken))
        {
            return new SaveSourcePageResponse(command.Outcome ?? PageOutcomes.Failed, null);
        }

        var last = await readings.Last(command.PageId, cancellationToken);
        // Retirée par l'administrateur pendant que la page attendait : elle le reste.
        if (last is { Outcome: PageOutcomes.Removed })
        {
            return new SaveSourcePageResponse(PageOutcomes.Removed, null);
        }

        var own = last is { Reason: PageOutcomes.Copy } ? null : last?.PostingId;
        var (outcome, reason, postingId) = command switch
        {
            { Outcome: null } => (last!.Outcome, last.Reason, last.PostingId),
            { Posting: { } posting } => await Keep(command, posting, own, cancellationToken),
            _ => await SetAside(command, last, own, cancellationToken),
        };
        await readings.Save(
            new PageReading(command.PageId, command.Night, command.ListHash, command.ContentHash, outcome, reason, postingId),
            cancellationToken);
        return new SaveSourcePageResponse(outcome, postingId);
    }

    // UC-120 R9 : une seule annonce par empreinte, écrite par la page d'où elle vient. Une copie n'y écrit rien : posée sur un site
    // ouvert à tous, elle glisserait son compte de messagerie dans la vraie annonce.
    private async Task<(string Outcome, string? Reason, Guid? PostingId)> Keep(
        SaveSourcePageCommand command, CatalogPosting posting, Guid? own, CancellationToken cancellationToken)
    {
        // Dans cet ordre : un retrait validé entre les deux lectures est vu.
        var other = await postings.FindByFingerprint(posting.Fingerprint, cancellationToken);
        if (await postings.IsRemoved(posting.Fingerprint, command.Night.AddDays(-PublishedPosting.RemovalDays), cancellationToken))
        {
            return (PageOutcomes.Removed, null, null);
        }

        var kept = other is { } id && id != own ? await postings.Get(id, cancellationToken) : null;
        // Une ancienne empreinte seulement : cette annonce est devenue un autre poste et n'absorbe pas le vrai.
        if (kept is not null && kept.Fingerprint == posting.Fingerprint)
        {
            return await Copy(command, posting, other!.Value, kept, cancellationToken);
        }

        // Déjà finie quand elle se lit : elle ne prend pas la place de la même annonce encore ouverte ailleurs.
        if (own is null && posting.VisibleUntil < command.Night)
        {
            return (PageOutcomes.NotAnOffer, PageOutcomes.Expired, null);
        }

        var names = await tradeNames.Find(TradeFinder.Keys(posting.Sheet.Title), cancellationToken);
        var words = posting.SearchWords(TradeFinder.Find(posting.Sheet.Title, names));
        if (own is { } mine && await ChangeInPlace(command.PageId, mine, posting, words, cancellationToken))
        {
            await readings.AddCount(command.ReadingId, ReadingCounts.Updated, cancellationToken);
            return (PageOutcomes.Kept, null, mine);
        }

        var added = ids.NewId();
        await postings.Add(added, posting, words, command.Night, cancellationToken);
        if (own is { } before)
        {
            await postings.CarryObtained(before, posting.Fingerprint, cancellationToken);
        }

        await readings.AddCount(command.ReadingId, ReadingCounts.Added, cancellationToken);
        return (PageOutcomes.Kept, null, added);
    }

    private async Task<(string Outcome, string? Reason, Guid? PostingId)> Copy(
        SaveSourcePageCommand command, CatalogPosting copy, Guid id, KeptPosting kept, CancellationToken cancellationToken)
    {
        await SaveContact(id, kept.Contact, PostingContact.AfterCopy(kept.Contact, PostingContact.Of(copy)), cancellationToken);
        await readings.AddCount(command.ReadingId, ReadingCounts.Duplicate, cancellationToken);
        return (PageOutcomes.Kept, PageOutcomes.Copy, id);
    }

    /// <returns>Faux quand la page décrit un autre poste alors que d'autres pages portent encore l'ancien : il leur reste.</returns>
    private async Task<bool> ChangeInPlace(
        Guid pageId, Guid id, CatalogPosting posting, IReadOnlyList<string> words, CancellationToken cancellationToken)
    {
        var kept = await postings.Get(id, cancellationToken);
        var isCopied = await readings.IsCopied(id, pageId, cancellationToken);
        if (isCopied && kept.Fingerprint != posting.Fingerprint)
        {
            return false;
        }

        await postings.Replace(id, posting, words, cancellationToken);
        await SaveContact(id, kept.Contact, PostingContact.AfterChange(kept.Contact, PostingContact.Of(posting), isCopied), cancellationToken);
        return true;
    }

    private Task SaveContact(Guid id, PostingContact? kept, PostingContact? contact, CancellationToken cancellationToken) =>
        contact == kept ? Task.CompletedTask : postings.SaveContact(id, contact, cancellationToken);

    private async Task<(string Outcome, string? Reason, Guid? PostingId)> SetAside(
        SaveSourcePageCommand command, PageReading? last, Guid? previous, CancellationToken cancellationToken)
    {
        var outcome = command.Outcome!;
        if (outcome == PageOutcomes.Money)
        {
            // UC-120 R8 : une annonce qui demande maintenant de l'argent sort de la base.
            if (previous is { } id)
            {
                await readings.ForgetCopies(id, command.PageId, cancellationToken);
                await postings.Remove(id, cancellationToken);
            }

            await readings.AddCount(command.ReadingId, ReadingCounts.Money, cancellationToken);
            return (outcome, command.Reason, null);
        }

        if (outcome == PageOutcomes.Failed)
        {
            await readings.AddCount(command.ReadingId, ReadingCounts.Failed, cancellationToken);
            var nights = await readings.FailedNights(command.PageId, command.ListHash, command.Night, cancellationToken) + 1;
            if (nights == PageOutcomes.MaxFailedNights)
            {
                await readings.AddCount(command.ReadingId, ReadingCounts.GivenUp, cancellationToken);
            }
        }

        // Une copie qui ne se lit pas cette nuit porte toujours son annonce, et reste une copie. Refusée par le site, elle ne sera plus
        // demandée : elle ne porte plus rien.
        if (outcome == PageOutcomes.Failed && command.Reason != PageOutcomes.Refused
            && last is { Reason: PageOutcomes.Copy, PostingId: { } copied })
        {
            return (outcome, PageOutcomes.Copy, copied);
        }

        // Une page qui échoue garde le lien vers son annonce, pour la mettre à jour quand elle se lira de nouveau.
        return (outcome, command.Reason, previous);
    }
}