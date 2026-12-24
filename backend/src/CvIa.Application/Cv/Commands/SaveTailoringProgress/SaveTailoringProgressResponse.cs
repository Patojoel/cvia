namespace CvIa.Application.Cv.Commands.SaveTailoringProgress;

public sealed record SaveTailoringProgressResponse(Guid TailoredCvId, string Step);