using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.EditGlobalCv;

/// <summary>UC-036 : enregistre le CV global modifié à la main, à partir de la <paramref name="Version"/> lue.</summary>
public sealed record EditGlobalCvCommand(Guid UserId, CvDocument Document, int Version) : ICommand<EditGlobalCvResponse>;