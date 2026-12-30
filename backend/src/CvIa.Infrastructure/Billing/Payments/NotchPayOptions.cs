using System.Diagnostics.CodeAnalysis;

namespace CvIa.Infrastructure.Billing.Payments;

/// <summary>
/// Section <c>Billing:Payments:NotchPay</c>. Le fournisseur n'est branché que si les deux clés sont réglées. Elles vivent dans
/// <c>dotnet user-secrets</c> en local et dans le coffre de l'hébergeur ailleurs, jamais dans un appsettings commité.
/// </summary>
internal sealed class NotchPayOptions
{
    /// <summary>La clé publique : seule clé des encaissements.</summary>
    public string? PublicKey { get; init; }

    /// <summary>La clé de hachage qui signe les webhooks.</summary>
    public string? WebhookSecret { get; init; }

    /// <summary>Le même hôte en test et en réel : ce sont les clés qui choisissent.</summary>
    public string BaseUrl { get; init; } = "https://api.notchpay.co";

    [MemberNotNullWhen(true, nameof(PublicKey), nameof(WebhookSecret))]
    public bool IsConfigured => !string.IsNullOrWhiteSpace(PublicKey) && !string.IsNullOrWhiteSpace(WebhookSecret);
}