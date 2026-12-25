namespace CvIa.Application.Ai.Commands.RecordAiCall;

public sealed record RecordAiCallResponse(Guid CallId, bool IsRecorded);