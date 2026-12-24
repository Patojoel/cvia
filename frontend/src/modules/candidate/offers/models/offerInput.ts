/** UC-050 à UC-052 : ce que le candidat peut donner, vérifié avant l'envoi (l'API revérifie). */
export const OFFER_TEXT_MIN = 100;
export const OFFER_TEXT_MAX = 15_000;
export const OFFER_IMAGE_MAX_BYTES = 10 * 1024 * 1024;
export const OFFER_IMAGE_ACCEPT = "image/jpeg,image/png,image/webp";
export const OFFER_LINK_MAX = 2048;

export const OFFER_SOURCE_TABS = ["link", "capture", "text"] as const;
export type OfferSourceTab = (typeof OFFER_SOURCE_TABS)[number];

/** R1 : l'onglet demandé par l'adresse, sinon Lien. */
export const sourceTabOf = (value: string | null): OfferSourceTab =>
  OFFER_SOURCE_TABS.find((tab) => tab === value) ?? "link";

export type OfferTextProblem = "empty" | "tooShort" | "tooLong";

export const offerTextProblem = (text: string): OfferTextProblem | null => {
  const length = text.trim().length;
  if (length === 0) return "empty";
  if (length < OFFER_TEXT_MIN) return "tooShort";
  return length > OFFER_TEXT_MAX ? "tooLong" : null;
};

export type OfferLinkProblem = "empty" | "invalid";

/** Un lien web (http ou https) ; le reste est refusé avant l'envoi. */
export const offerLinkProblem = (url: string): OfferLinkProblem | null => {
  const trimmed = url.trim();
  if (trimmed === "") return "empty";
  if (trimmed.length > OFFER_LINK_MAX) return "invalid";
  try {
    const parsed = new URL(trimmed);
    return parsed.protocol === "http:" || parsed.protocol === "https:"
      ? null
      : "invalid";
  } catch {
    return "invalid";
  }
};

export type OfferImageProblem = "type" | "size";

export const offerImageProblem = (file: {
  size: number;
  type: string;
}): OfferImageProblem | null => {
  if (!OFFER_IMAGE_ACCEPT.split(",").includes(file.type)) return "type";
  return file.size > OFFER_IMAGE_MAX_BYTES ? "size" : null;
};

/** Une ligne par élément (missions, compétences) : lignes vides retirées. */
export const linesOf = (text: string): string[] =>
  text
    .split("\n")
    .map((line) => line.trim())
    .filter((line) => line !== "");

/**
 * UC-052 R4 : la page d'une offre copiée en entier (« Tout sélectionner ») :
 * lignes vides en trop retirées, puis coupée à la limite, comme la lecture d'un lien.
 */
export const pastedOfferText = (text: string): string =>
  text
    .split(/\r?\n/)
    .map((line) => line.trim())
    .join("\n")
    .replace(/\n{3,}/g, "\n\n")
    .trim()
    .slice(0, OFFER_TEXT_MAX);

/** Un site qui bloque la lecture automatique répond une erreur, ou une page de vérification qui n'est pas une offre. */
const BLOCKED_LINK_CODES = ["JOB_OFFER_LINK_UNREADABLE", "NOT_A_JOB_OFFER"];

/** UC-052 R4 : le candidat, lui, peut ouvrir la page : on lui propose de la copier. */
export const canPasteBlockedOffer = (
  source: string,
  errorCode: string | null,
): boolean =>
  source === "link" &&
  errorCode !== null &&
  BLOCKED_LINK_CODES.includes(errorCode);

/** Le lien donné, gardé dans l'état de navigation (`{ link }`) ; tout autre contenu est ignoré. */
export const submittedLinkOf = (state: unknown): string | null => {
  if (typeof state !== "object" || state === null || !("link" in state))
    return null;
  const { link } = state;
  return typeof link === "string" && offerLinkProblem(link) === null
    ? link.trim()
    : null;
};
