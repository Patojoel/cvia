import type { LetterTone } from "../../models/CoverLetter";

/** UC-060 : l'id du CV adapté vient du front ; une nouvelle clé par demande. */
export interface RequestTailoredCvCommand {
  tailoredCvId: string;
  offerId: string;
  language: "fr" | "en";
  idempotencyKey: string;
  /** UC-062 R2 : avec un ton, la lettre est écrite avec le CV (4 crédits en tout). */
  letterTone?: LetterTone;
}
