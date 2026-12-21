namespace CvIa.Application.Identity.Ports;

/// <summary>Un jeton de renouvellement neuf : la valeur part dans le cookie, seule l'empreinte est gardée.</summary>
public sealed record NewRefreshToken(string Value, byte[] Hash)
{
    public override string ToString() => "[redacted]";
}

public interface IRefreshTokenGenerator
{
    NewRefreshToken New();

    /// <summary>L'empreinte SHA-256 d'un jeton présenté.</summary>
    byte[] Hash(string value);
}