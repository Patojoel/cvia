namespace CvIa.Domain.Shared.Errors;

/// <summary>
/// Marque un refus qui doit laisser une trace : le dispatcher valide la transaction avant de relancer l'erreur
/// (code faux compté, jeton rejoué qui termine la session).
/// </summary>
public interface IRecordedRefusal;