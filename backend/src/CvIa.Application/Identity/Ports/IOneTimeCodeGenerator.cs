namespace CvIa.Application.Identity.Ports;

public interface IOneTimeCodeGenerator
{
    /// <summary>Un code de 6 chiffres, zéros de tête compris.</summary>
    string Generate();
}