namespace CvIa.Application.Identity.Ports;

/// <summary>Un jeton de lien neuf : la valeur part dans l'e-mail, seule l'empreinte est gardée.</summary>
public sealed record NewEmailConfirmationToken(string Value, byte[] Hash)
{
    public override string ToString() => "[redacted]";
}

public interface IEmailConfirmationTokenGenerator
{
    NewEmailConfirmationToken New();
}