/** La nature d'un mouvement ; `other` pour une nature que ce front ne connaît pas encore. */
export type CreditEntryKind = "welcome_bonus" | "purchase" | "other";

/** Un mouvement du grand livre (UC-021 R9). */
export interface CreditEntry {
  id: string;
  kind: CreditEntryKind;
  amount: number;
  createdAt: string;
  /** Échéance des crédits offerts ; `null` s'ils n'expirent pas. */
  expiresAt: string | null;
}

/** Le solde et les derniers mouvements, du plus récent au plus ancien. */
export interface MyCredits {
  balance: number;
  entries: CreditEntry[];
}

/** UC-020 : les crédits de bienvenue reçus, s'il y en a. */
export const welcomeBonusOf = (credits: MyCredits): CreditEntry | undefined =>
  credits.entries.find((entry) => entry.kind === "welcome_bonus");

/** UC-021 R11 : les crédits de bienvenue à annoncer, si le message n'a pas déjà été vu ici. */
export const welcomeBonusToAnnounce = (
  credits: MyCredits,
  alreadySeen: boolean,
): CreditEntry | undefined =>
  alreadySeen ? undefined : welcomeBonusOf(credits);

/**
 * UC-020 R7 : les crédits arrivent quelques secondes après la vérification du
 * numéro. Un compte avec un numéro mais sans aucun mouvement relit bientôt.
 */
export const shouldRecheckSoon = (
  credits: MyCredits,
  phoneNumber: string | null,
): boolean => phoneNumber !== null && credits.entries.length === 0;
