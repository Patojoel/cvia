const KEY = "cv-ia:push-subscription";

/** L'id de l'abonnement de ce téléphone (pas un secret, jamais de jeton). */
export const pushSubscriptionStorage = {
  read: (): string | null => {
    try {
      return localStorage.getItem(KEY);
    } catch {
      return null;
    }
  },
  /** `null` efface. */
  write: (id: string | null): void => {
    try {
      if (id === null) localStorage.removeItem(KEY);
      else localStorage.setItem(KEY, id);
    } catch {
      // Stockage indisponible : l'écran reproposera « Me prévenir ».
    }
  },
};
