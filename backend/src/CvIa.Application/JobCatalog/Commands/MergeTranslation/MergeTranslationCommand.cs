using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Commands.MergeTranslation;

/// <summary>UC-120 R9 : la même annonce en deux langues.</summary>
public sealed record MergeTranslationCommand(Guid KeptId, Guid OtherId, DateOnly Night) : ICommand<MergeTranslationResponse>;