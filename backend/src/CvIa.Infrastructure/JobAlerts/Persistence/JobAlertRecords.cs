namespace CvIa.Infrastructure.JobAlerts.Persistence;

/// <summary>UC-103 : une alerte d'offres. <c>town</c> et <c>contract_type</c> vides : partout, tout contrat.</summary>
internal sealed class JobAlertRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Job { get; set; } = "";
    public string Town { get; set; } = "";
    public string ContractType { get; set; } = "";
    public string MinLevel { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>Une annonce comparée au CV, insérée une fois ; trop loin du CV, elle reste sans être montrée.</summary>
internal sealed class JobAlertOfferRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid AlertId { get; set; }
    public string Posting { get; set; } = "";
    public string UrlHash { get; set; } = "";
    public string Level { get; set; } = "";
    public DateTimeOffset FoundAt { get; set; }
}

/// <summary>R3 : la dernière recherche faite pour les alertes, partagée entre les comptes (annonces publiques : pas de <c>user_id</c>, exception notée).</summary>
internal sealed class AlertSearchRecord
{
    public string QueryHash { get; set; } = "";
    public string Postings { get; set; } = "";
    public DateTimeOffset SearchedAt { get; set; }
}