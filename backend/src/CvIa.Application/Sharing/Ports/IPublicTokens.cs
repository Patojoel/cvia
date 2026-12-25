namespace CvIa.Application.Sharing.Ports;

/// <summary>Tire le jeton d'un lien public : 128 bits de hasard cryptographique, utilisables dans une adresse.</summary>
public interface IPublicTokens
{
    string Next();
}