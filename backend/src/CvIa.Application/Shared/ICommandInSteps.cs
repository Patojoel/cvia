namespace CvIa.Application.Shared;

/// <summary>
/// Marque une commande qui enchaîne des étapes séparées par un appel réseau (ex. lancer un encaissement) : le dispatcher n'ouvre pas
/// de transaction pour elle, et chaque commande que son handler envoie a la sienne. Une étape validée le reste si la suivante échoue :
/// le handler écrit lui-même la commande qui la referme. Le handler n'écrit rien d'autre que par ces commandes.
/// </summary>
public interface ICommandInSteps;