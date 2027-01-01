using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Commands.LearnTrades;

/// <summary>Les noms que l'IA a rangés, et les métiers des annonces qui les portent.</summary>
public sealed record LearnTradesCommand(
    IReadOnlyList<TradeName> Names, IReadOnlyDictionary<Guid, IReadOnlyList<string>> Postings)
    : ICommand<LearnTradesResponse>;