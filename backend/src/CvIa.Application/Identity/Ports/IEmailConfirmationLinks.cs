namespace CvIa.Application.Identity.Ports;

/// <summary>Construit le lien envoyé par e-mail à partir de l'adresse publique du front, jamais de celle de la requête.</summary>
public interface IEmailConfirmationLinks
{
    string For(string token);
}