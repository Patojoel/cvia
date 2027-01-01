using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Commands.ImportJobSources;

public sealed class ImportJobSourcesHandler(ISourceListFile files, JobSourceImporter importer)
    : ICommandHandler<ImportJobSourcesCommand, ImportJobSourcesResponse>
{
    public async Task<ImportJobSourcesResponse> Handle(ImportJobSourcesCommand command, CancellationToken cancellationToken)
    {
        JobSourceList.ThrowIfTooLarge(command.Content.Length);
        var import = await importer.Import(
            command.CountryCode, files.Read(command.Content), command.IsCountryConfirmed, command.ActorId, cancellationToken);
        return new ImportJobSourcesResponse(import.Added.Count, import.Known, import.WithoutAddress);
    }
}