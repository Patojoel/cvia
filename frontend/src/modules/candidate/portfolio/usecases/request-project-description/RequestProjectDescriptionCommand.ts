/** UC-102 : 1 crédit ; l'id vient du front (UUID v7). */
export interface RequestProjectDescriptionCommand {
  descriptionId: string;
  title: string;
  role: string;
  notes: string;
  language: "fr" | "en";
  /** La même clé renvoyée ne débite qu'une fois. */
  idempotencyKey: string;
}
