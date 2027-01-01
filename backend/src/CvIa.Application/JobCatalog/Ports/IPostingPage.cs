using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Ports;

/// <summary>
/// La page d'une annonce : son texte visible, coupé à une longueur, et, s'il y est, son bloc <c>JobPosting</c>. <c>Failure</c> : pourquoi
/// elle n'a pas été lue. <c>AsksMoney</c> : le texte entier, ou un texte tenu pour caché, demande de l'argent. <c>MoneyBeyond</c> : les
/// phrases d'après la coupe qui parlent d'argent, pour l'assistant seulement.
/// </summary>
public sealed record PostingPage(
    string VisibleText, PostingDraft? Structured, string? Failure = null, bool AsksMoney = false, string MoneyBeyond = "");

/// <summary>Lit une page, sans suivre aucun de ses liens ni ouvrir de fichier.</summary>
public interface IPostingPage
{
    Task<PostingPage> Read(string url, CancellationToken cancellationToken);
}