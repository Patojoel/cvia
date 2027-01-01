using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Commands.CloseSourcePage;

/// <summary>UC-120 R11 : la page d'une annonce sortie de la liste est fermée.</summary>
public sealed record CloseSourcePageCommand(Guid ReadingId, Guid PageId) : ICommand<CloseSourcePageResponse>;