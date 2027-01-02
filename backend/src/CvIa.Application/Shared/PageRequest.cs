namespace CvIa.Application.Shared;

/// <summary>Une page numérotée, pour un écran qui montre « page 2 sur 5 » : le total se compte d'abord, la page se borne ensuite.</summary>
public sealed record PageRequest(int Number, int Size)
{
    public const int DefaultSize = 10;
    public const int MaxSize = 50;

    /// <summary>La route refuse déjà une taille hors bornes ; celle qui l'oublierait ne lit ni zéro ligne ni toute la table.</summary>
    public static PageRequest Of(int? number, int? size) => new(number ?? 1, Math.Clamp(size ?? DefaultSize, 1, MaxSize));

    /// <summary>Après <see cref="Within"/> seulement : un numéro non borné déborderait.</summary>
    public int Skip => (Number - 1) * Size;

    /// <summary>Une page qui n'existe pas (ligne retirée, adresse modifiée) devient la plus proche.</summary>
    public PageRequest Within(int total) => this with { Number = Math.Clamp(Number, 1, Math.Max(1, (int)(((long)total + Size - 1) / Size))) };
}