using CvIa.Application.Shared;

namespace CvIa.Application.Admin.Commands.OpenSupportAccountView;

/// <summary>UC-075 : ouvrir la fiche de support d'un compte. Une commande, car l'ouverture est inscrite au journal (UC-073 R4).</summary>
/// <param name="AdminId">Vient d'<c>ICurrentUser</c>.</param>
/// <param name="AccountId">Le compte regardé.</param>
public sealed record OpenSupportAccountViewCommand(Guid AdminId, Guid AccountId) : ICommand<OpenSupportAccountViewResponse>;