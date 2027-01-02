/**
 * La nature d'un mouvement ; `other` pour une nature que ce front ne connaît
 * pas encore. `expiry` : crédits offerts échus (UC-024) ; `debit` et `refund` :
 * crédits pris puis rendus par une action IA (UC-025). `referral_bonus` :
 * crédits du parrainage (UC-106) ; `adjustment` : correction par le support.
 */
export type CreditEntryKind =
  | "welcome_bonus"
  | "referral_bonus"
  | "purchase"
  | "expiry"
  | "debit"
  | "refund"
  | "adjustment"
  | "other";

/** Un mouvement du grand livre (UC-021 R9). */
export interface CreditEntry {
  id: string;
  kind: CreditEntryKind;
  amount: number;
  createdAt: string;
  /** Échéance des crédits offerts ; `null` s'ils n'expirent pas. */
  expiresAt: string | null;
}

/** Une page de l'historique complet, du plus récent au plus ancien. */
export interface CreditEntriesPage {
  entries: CreditEntry[];
  page: number;
  total: number;
}

/** Le solde et les derniers mouvements, du plus récent au plus ancien. */
export interface MyCredits {
  balance: number;
  /** La part offerte du solde, dépensée en premier et qui peut expirer (UC-024). */
  offered: number;
  entries: CreditEntry[];
  /** Ce que recevra un compte sans numéro en vérifiant le sien ; 0 sinon (UC-021 R12). */
  pendingWelcomeBonus: number;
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

/**
 * UC-021 R12 : le numéro vient d'être vérifié. Les crédits de bienvenue sont en
 * route ; si rien n'est là après l'attente (`hasWaited`), ce numéro les a sans
 * doute déjà reçus (UC-020 R1).
 */
export const welcomeArrival = (
  credits: MyCredits,
  phoneNumber: string | null,
  hasWaited: boolean,
): "none" | "arriving" | "missing" => {
  if (!shouldRecheckSoon(credits, phoneNumber)) return "none";
  return hasWaited ? "missing" : "arriving";
};

/**
 * UC-024 : les crédits offerts encore dans le solde et l'échéance la plus
 * proche, à rappeler sous le solde ; rien s'il n'en reste pas.
 */
export const offeredReminder = (
  credits: MyCredits,
  now: Date,
): { count: number; expiresAt: string } | undefined => {
  if (credits.offered <= 0) return undefined;
  const next = credits.entries
    .filter((entry) => entry.amount > 0 && entry.expiresAt)
    .map((entry) => entry.expiresAt as string)
    .filter((expiresAt) => new Date(expiresAt) > now)
    .sort()[0];
  return next ? { count: credits.offered, expiresAt: next } : undefined;
};
