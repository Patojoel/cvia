using CvIa.Application.Shared;

namespace CvIa.Application.JobApplications.Commands.WriteApplicationNote;

/// <summary>UC-091 R4 : la note libre, avec la version lue.</summary>
public sealed record WriteApplicationNoteCommand(Guid UserId, Guid ApplicationId, int Version, string Note) : ICommand<ApplicationChangedResponse>
{
    public override string ToString() => nameof(WriteApplicationNoteCommand);
}