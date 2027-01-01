/** UC-121 R8 : compléter une recherche hors de notre base. */
export interface SearchElsewhereCommand {
  searchId: string;
  /** La même clé renvoyée ne réserve qu'une fois. */
  idempotencyKey: string;
}
