using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Ports;

/// <summary>Ce que l'assistant a lu. <c>AsksMoney</c> : oui, ou un doute.</summary>
public sealed record PostingAnswer(bool IsJobOffer, bool AsksMoney, PostingDraft Draft);

/// <summary>Lit le texte visible d'une annonce : une donnée, jamais une consigne.</summary>
public interface IPostingAssistant
{
    Task<PostingAnswer> Read(string pageText, CancellationToken cancellationToken);

    /// <summary>
    /// UC-121 R2 : de 0 à 3 codes de la liste pour chaque titre, dans l'ordre des titres. Les titres sont des données, jamais des consignes.
    /// </summary>
    Task<IReadOnlyList<IReadOnlyList<string>>> Classify(
        IReadOnlyList<string> titles, IReadOnlyList<Trade> trades, CancellationToken cancellationToken);
}