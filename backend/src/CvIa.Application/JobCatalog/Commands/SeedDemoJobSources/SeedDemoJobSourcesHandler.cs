using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Commands.SeedDemoJobSources;

/// <summary>Sites inventés en <c>.exemple.test</c>, qu'aucune lecture ne peut joindre. Relancée, elle ne double rien.</summary>
public sealed class SeedDemoJobSourcesHandler(JobSourceImporter importer)
    : ICommandHandler<SeedDemoJobSourcesCommand, SeedDemoJobSourcesResponse>
{
    private static readonly SourceListRow[] Cameroon =
    [
        Site("Sawa Emploi (démo)", "Site d'emploi", "sawa-emploi", "/offres", SourceModes.Html),
        Site("Mboa Carrières (démo)", "Cabinet de recrutement", "mboa-carrieres", "/jobs.xml", SourceModes.Rss),
        Site("Office du travail du Wouri (démo)", "Organisme public", "travail-wouri", null, null),
        Site("Bafoussam Métiers (démo)", "Site d'emploi", "bafoussam-metiers", "/sitemap.xml", SourceModes.Sitemap),
        Site("Garoua Recrute (démo)", "Employeur", "garoua-recrute", "/carrieres", SourceModes.Html),
    ];

    private static readonly SourceListRow[] Canada =
    [
        Site("Boréal Carrières (démo)", "Gouvernement et administrations", "boreal-carrieres", "/api/jobs", SourceModes.Api),
        Site("Rive-Sud Emplois (démo)", "Municipalité", "rive-sud-emplois", "/emplois", SourceModes.Html),
        Site("Prairie Jobs (démo)", "Site d'emploi", "prairie-jobs", null, SourceModes.Browser),
    ];

    public async Task<SeedDemoJobSourcesResponse> Handle(SeedDemoJobSourcesCommand command, CancellationToken cancellationToken)
    {
        var cameroon = await importer.Import("CM", Cameroon, isCountryConfirmed: true, actorId: null, cancellationToken);
        var canada = await importer.Import("CA", Canada, isCountryConfirmed: true, actorId: null, cancellationToken);
        return new SeedDemoJobSourcesResponse(cameroon.Added.Count + canada.Added.Count);
    }

    private static SourceListRow Site(string name, string category, string host, string? listPath, string? mode) => new(
        name,
        category,
        $"https://{host}.exemple.test",
        listPath is null ? null : $"https://{host}.exemple.test{listPath}",
        mode);
}