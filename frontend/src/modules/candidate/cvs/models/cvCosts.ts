/** UC-034 : le coût de la lecture d'un ancien CV, rendu si elle échoue. Créer son CV à la main est gratuit (UC-038). */
export const CV_IMPORT_COST = 3;

/** Le solde couvre-t-il le coût ? Sinon l'écran propose de recharger. */
export const canAfford = (balance: number | undefined, cost: number): boolean =>
  balance !== undefined && balance >= cost;

/** Le solde après un achat, jamais sous zéro ; inconnu tant que le solde ne s'est pas lu. */
export const balanceAfter = (
  balance: number | undefined,
  cost: number,
): number | undefined =>
  balance === undefined ? undefined : Math.max(0, balance - cost);
