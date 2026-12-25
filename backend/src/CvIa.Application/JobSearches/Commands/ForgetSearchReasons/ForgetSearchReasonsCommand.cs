using CvIa.Application.Shared;

namespace CvIa.Application.JobSearches.Commands.ForgetSearchReasons;

/// <summary>UC-037 : les raisons des offres trouvées citent le CV supprimé ; elles s'effacent avec lui.</summary>
public sealed record ForgetSearchReasonsCommand(Guid UserId) : ICommand<ForgetSearchReasonsResponse>;