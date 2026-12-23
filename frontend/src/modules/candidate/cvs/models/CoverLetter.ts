import { TAILOR_COST } from "./TailoredCv";

export type CoverLetterStatus = "writing" | "ready" | "failed";

/** UC-062 R3 : formel (par défaut), administratif, moderne. */
export const LETTER_TONES = ["formal", "administrative", "modern"] as const;
export type LetterTone = (typeof LETTER_TONES)[number];

/** UC-062 : la lettre d'un CV adapté ; son texte reste celui de la dernière écriture réussie. */
export interface CoverLetter {
  tailoredCvId: string;
  status: CoverLetterStatus;
  /** Pourquoi la dernière demande a échoué (crédits rendus). */
  errorCode: string | null;
  tone: LetterTone;
  language: "fr" | "en";
  body: string | null;
  version: number;
  updatedAt: string;
}

/** UC-062 R2 : une lettre seule. */
export const LETTER_COST = 2;
/** UC-062 R2 : le CV avec sa lettre, 4 crédits au lieu de 5. */
export const TAILOR_WITH_LETTER_COST = TAILOR_COST + 1;
/** UC-062 R7 : le texte retouché à la main. */
export const LETTER_MAX = 5000;
export const LETTER_POLL_MS = 2000;

export const isLetterTone = (value: string): value is LetterTone =>
  (LETTER_TONES as readonly string[]).includes(value);

/** Le prix du bouton de génération : avec ou sans la lettre. */
export const tailorCost = (withLetter: boolean): number =>
  withLetter ? TAILOR_WITH_LETTER_COST : TAILOR_COST;

/** La lettre se relit tant qu'elle s'écrit. */
export const letterPollingInterval = (
  letter: Pick<CoverLetter, "status"> | undefined,
): number => (letter?.status === "writing" ? LETTER_POLL_MS : 0);

/** UC-062 R7 : 1 à 5 000 caractères, espaces du bord ignorés. */
export const isLetterBodyValid = (body: string): boolean => {
  const length = body.trim().length;
  return length > 0 && length <= LETTER_MAX;
};

/** UC-062 R6 : partager le texte sur WhatsApp (lien universel, sans compte). */
export const whatsAppShareUrl = (body: string): string =>
  `https://wa.me/?text=${encodeURIComponent(body)}`;
