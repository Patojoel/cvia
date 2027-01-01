using CvIa.Application.JobCatalog.Ports;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.JobCatalog;

namespace CvIa.Infrastructure.JobCatalog.Reading;

/// <summary>Aucun fournisseur IA : une annonce sans bloc structuré ne se lit pas.</summary>
internal sealed class UnavailablePostingAssistant : IPostingAssistant
{
    public Task<PostingAnswer> Read(string pageText, CancellationToken cancellationToken) => throw new AiUnavailable();

    public Task<IReadOnlyList<IReadOnlyList<string>>> Classify(
        IReadOnlyList<string> titles, IReadOnlyList<Trade> trades, CancellationToken cancellationToken) => throw new AiUnavailable();
}