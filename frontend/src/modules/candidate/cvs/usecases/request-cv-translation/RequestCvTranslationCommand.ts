/** UC-097 : l'id de la traduction vient du front (UUID v7). */
export interface RequestCvTranslationCommand {
  translationId: string;
  /** `null` : le CV global. */
  sourceCvId: string | null;
  language: "fr" | "en";
  /** La même clé renvoyée ne débite qu'une fois. */
  idempotencyKey: string;
}
