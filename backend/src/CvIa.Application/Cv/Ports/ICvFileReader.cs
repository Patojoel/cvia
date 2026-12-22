using CvIa.Domain.Ai;

namespace CvIa.Application.Cv.Ports;

/// <summary>UC-034 : le texte d'un PDF ou d'un Word ; une image passe telle quelle. Fichier illisible : <see cref="Domain.Cv.Errors.CvFileNotSupported"/>.</summary>
public interface ICvFileReader
{
    CvSource Read(AiJobInput input);
}