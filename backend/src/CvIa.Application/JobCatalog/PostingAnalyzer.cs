using System.Data.Common;

using CvIa.Application.Ai;
using CvIa.Application.JobCatalog.Ports;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.Shared.Errors;

namespace CvIa.Application.JobCatalog;

/// <summary>Ce qu'une page donne : la fiche et ce qui a été lu, ou la raison (un code) pour laquelle rien n'est gardé.</summary>
public sealed record PostingAnalysis(CatalogReading? Reading, string? Reason, PostingDraft? Draft = null);

/// <summary>
/// La lecture d'une page, la même à l'essai et la nuit : l'argent demandé, le bloc de la page sans IA, l'assistant s'il ne dit pas le
/// poste ou si la page parle d'argent hors du salaire, puis la garde.
/// </summary>
public sealed class PostingAnalyzer(AiCallContext callers, TimeProvider clock)
{
    public static bool AsksMoney(PostingPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        return page.AsksMoney || MoneyRequests.Asks(page.VisibleText);
    }

    /// <summary>
    /// Une page piégée : toute exception de lecture. Ni l'arrêt demandé, ni une erreur métier, ni une panne de la base de données.
    /// </summary>
    public static bool IsTrap(Exception error, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(error);
        if (error is DomainError || cancellationToken.IsCancellationRequested)
        {
            return false;
        }

        for (var cause = error; cause is not null; cause = cause.InnerException)
        {
            if (cause is DbException)
            {
                return false;
            }
        }

        return true;
    }

    public async Task<PostingAnalysis> Analyze(
        string url,
        PostingPage page,
        string countryCode,
        Guid jobId,
        Func<string, CancellationToken, Task<PostingAnswer>> ask,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(ask);
        if (AsksMoney(page))
        {
            return new PostingAnalysis(null, "money");
        }

        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var structured = page.Structured is { } block && PostingGuard.Check(url, block, page.VisibleText, today) is { Title.Length: > 0 } found
            ? found
            : null;
        if (structured is not null && page.MoneyBeyond.Length == 0 && !MoneyRequests.Mentions(page.VisibleText, page.Structured!.Salary))
        {
            return new PostingAnalysis(structured, null, page.Structured);
        }

        try
        {
            using var caller = callers.ForSource(countryCode, jobId);
            var answer = await ask($"{page.VisibleText}\n{page.MoneyBeyond}".TrimEnd(), cancellationToken);
            return answer.AsksMoney ? new PostingAnalysis(null, "money")
                : structured is not null ? new PostingAnalysis(structured, null, page.Structured)
                : !answer.IsJobOffer ? new PostingAnalysis(null, "not_an_offer")
                : new PostingAnalysis(PostingGuard.Check(url, answer.Draft, page.VisibleText, today), null, answer.Draft);
        }
        catch (AiOutputRejected)
        {
            return new PostingAnalysis(null, "unreadable_answer");
        }
        catch (AiUnavailable)
        {
            return new PostingAnalysis(null, "ai_unavailable");
        }
    }
}