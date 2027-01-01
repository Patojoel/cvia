/** UC-121 A3 : obtenir les autres offres du matin d'une alerte. */
export interface ObtainAlertOffersCommand {
  alertId: string;
  /** L'id de la recherche créée (UUID v7 du front). */
  searchId: string;
  offers: number;
  /** La même clé renvoyée ne débite qu'une fois. */
  idempotencyKey: string;
}
