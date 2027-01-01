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

/// <summary>Une annonce donnée par une alerte, insérée une fois.</summary>
internal sealed class JobAlertOfferRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid AlertId { get; set; }
    public string Posting { get; set; } = "";
    public string Level { get; set; } = "";
    public DateTimeOffset FoundAt { get; set; }
}