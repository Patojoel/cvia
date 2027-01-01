using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Commands.ChangeJobSourceAccess;

/// <summary>UC-119 R6 : l'adresse de la liste d'offres et le mode de lecture.</summary>
public sealed record ChangeJobSourceAccessCommand(Guid AdminId, Guid SourceId, int Version, string? ListUrl, string? Mode, string? Platform, string? LinkFilter, string? RequestBody)
    : ICommand<ChangeJobSourceAccessResponse>;