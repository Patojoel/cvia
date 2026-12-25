namespace CvIa.Application.Portfolios.Commands.RequestProjectDescription;

public sealed record RequestProjectDescriptionResponse(Guid DescriptionId, Guid JobId, int Credits);