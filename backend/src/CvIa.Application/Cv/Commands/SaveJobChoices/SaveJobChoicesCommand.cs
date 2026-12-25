using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.SaveJobChoices;

/// <summary>UC-093 R5 : garder les propositions d'un métier pour tous les candidats.</summary>
public sealed record SaveJobChoicesCommand(JobChoicesSubject Subject, JobChoices Choices) : ICommand<SaveJobChoicesResponse>;