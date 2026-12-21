namespace CvIa.Domain.Identity;

/// <summary>Identifiant d'un appareil (téléphone ou navigateur) : UUID v7 généré par le backend, gardé dans le cookie <c>cvia_device</c>.</summary>
public readonly record struct DeviceId(Guid Value);