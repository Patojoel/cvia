namespace CvIa.Application.Cv.Commands.AnswerOfferQuestions;

/// <summary><paramref name="IsGlobalCvEnriched"/> : au moins un oui est entré au CV global (R5).</summary>
public sealed record AnswerOfferQuestionsResponse(Guid OfferId, bool IsGlobalCvEnriched);