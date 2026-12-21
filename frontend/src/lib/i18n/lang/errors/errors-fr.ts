/** Une clé par `ErrorKind` (`shared/errors/getErrorState.ts`) : pourquoi, et quoi faire ensuite. */
export const errorsFrLang = {
  "errors.network":
    "Pas de connexion au serveur. Vérifiez votre connexion Internet, puis réessayez.",
  "errors.unauthorized":
    "Votre session a expiré. Reconnectez-vous pour continuer.",
  "errors.forbidden": "Vous n'avez pas accès à cette page.",
  "errors.notFound": "Cet élément n'existe plus ou a été supprimé.",
  "errors.conflict":
    "Cet élément a changé entre-temps. Rechargez la page, puis réessayez.",
  "errors.validation":
    "Certaines informations sont invalides. Corrigez les champs signalés.",
  "errors.business": "Cette action n'est pas possible pour le moment.",
  "errors.rateLimited":
    "Trop de tentatives. Patientez une minute, puis réessayez.",
  "errors.server":
    "Le service rencontre un problème. Réessayez dans quelques minutes.",
  "errors.unknown": "Une erreur inattendue est survenue. Réessayez.",
} as const;
