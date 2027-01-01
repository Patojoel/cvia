using CvIa.Application.JobCatalog.Ports;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobOffers;

namespace CvIa.Infrastructure.JobCatalog.Reading;

/// <summary>La page d'une annonce : son bloc structuré et son texte visible. Aucun de ses liens n'est suivi, aucun fichier ouvert.</summary>
internal sealed class PostingPageReader(SiteVisit visit) : IPostingPage
{
    private const int MaxMoneyBeyond = 2_000;

    public async Task<PostingPage> Read(string url, CancellationToken cancellationToken)
    {
        var answer = await visit.Get(new Uri(url), cancellationToken);
        if (answer.Failure is { } failure)
        {
            return new PostingPage("", null, failure);
        }

        if (answer.MediaType is not (null or "text/html" or "application/xhtml+xml" or "text/plain"))
        {
            return new PostingPage("", null, "unreadable");
        }

        using var document = HtmlPages.TryParse(answer.Body, answer.Charset, cancellationToken);
        if (document?.Body is not { } body || VisibleText.Of(body, JobOfferRules.MaxText, cancellationToken) is not { Visible.Length: > 0 } text)
        {
            return new PostingPage("", null, "unreadable");
        }

        // La coupe tombe où elle veut : la phrase qu'elle partage est jugée entière.
        var asksMoney = MoneyRequests.Asks(text.Visible + text.Beyond) || MoneyRequests.Asks(text.Hidden);
        return new PostingPage(
            text.Visible, SchemaJobPosting.In(document), AsksMoney: asksMoney, MoneyBeyond: MoneyRequests.Passages(text.Beyond, MaxMoneyBeyond));
    }
}