using CvIa.Application.Shared;

namespace CvIa.Application.JobApplications.Commands.ForgetWrittenMessages;

/// <summary>UC-037 : les messages écrits par l'assistant racontent le CV supprimé ; ils s'effacent avec lui.</summary>
public sealed record ForgetWrittenMessagesCommand(Guid UserId) : ICommand<ForgetWrittenMessagesResponse>;