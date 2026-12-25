using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Shared;

namespace CvIa.Domain.Ai;

/// <summary>UC-084 : la version choisie d'une famille de consignes (clé : la famille).</summary>
public sealed class ActivePromptVersion : Aggregate
{
    private ActivePromptVersion(string family) => Family = family;

    private ActivePromptVersion(string family, string chosen, DateTimeOffset activatedAt, int version)
        : base(version)
    {
        Family = family;
        Chosen = chosen;
        ActivatedAt = activatedAt;
    }

    public string Family { get; }

    /// <summary>Vide tant que rien n'est choisi.</summary>
    public string Chosen { get; private set; } = "";

    public DateTimeOffset ActivatedAt { get; private set; }

    public static ActivePromptVersion Unset(string family) => new(family);

    public static ActivePromptVersion Restore(string family, string chosen, DateTimeOffset activatedAt, int version) =>
        new(family, chosen, activatedAt, version);

    /// <summary>R2. Le même choix renvoyé ne change rien (RC4), même si la version lue est périmée.</summary>
    public bool Activate(PromptFamily delivered, string versionName, int expectedVersion, Guid actorId, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(delivered);
        if (versionName == Chosen)
        {
            return false;
        }

        ThrowIfStale(expectedVersion);
        if (!delivered.Delivers(versionName))
        {
            throw new PromptVersionUnknown();
        }

        Record(new PromptVersionActivated(Family, delivered.Effective(Chosen).Name, versionName, actorId, now));
        Chosen = versionName;
        ActivatedAt = now;
        return true;
    }
}