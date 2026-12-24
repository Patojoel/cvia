using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.AnswerOfferQuestions;

/// <summary>UC-068 : les réponses du candidat aux questions de l'offre, gratuites.</summary>
public sealed record AnswerOfferQuestionsCommand(Guid UserId, Guid OfferId, IReadOnlyList<GivenAnswer> Answers) : ICommand<AnswerOfferQuestionsResponse>;