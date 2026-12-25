using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.SaveOfferGrid;

/// <summary>UC-094 R1 : garde la grille d'une offre, avec l'empreinte de la fiche dont elle vient.</summary>
public sealed record SaveOfferGridCommand(Guid UserId, Guid OfferId, Assessed<OfferGrid> Grid) : ICommand<SaveOfferGridResponse>;