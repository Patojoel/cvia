const welcomeBonusSeenKey = (userId: string) =>
  `cv-ia:welcome-bonus-seen:${userId}`;

/**
 * UC-021 R11 : le message des crédits de bienvenue ne s'affiche qu'une fois
 * sur ce téléphone (ce navigateur), pour ce compte.
 */
export const creditsLocalStorage = {
  isWelcomeBonusSeen: (userId: string): boolean => {
    try {
      return localStorage.getItem(welcomeBonusSeenKey(userId)) === "1";
    } catch {
      return false;
    }
  },
  setWelcomeBonusSeen: (userId: string): void => {
    try {
      localStorage.setItem(welcomeBonusSeenKey(userId), "1");
    } catch {
      // Stockage indisponible (navigation privée) : le message reviendra.
    }
  },
};
