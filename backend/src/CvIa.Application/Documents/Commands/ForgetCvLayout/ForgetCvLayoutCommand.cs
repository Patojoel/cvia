using CvIa.Application.Shared;

namespace CvIa.Application.Documents.Commands.ForgetCvLayout;

/// <summary>UC-037 : le CV global est supprimé, sa mise en page aussi ; le prochain CV repart du format du pays.</summary>
public sealed record ForgetCvLayoutCommand(Guid UserId) : ICommand<ForgetCvLayoutResponse>;