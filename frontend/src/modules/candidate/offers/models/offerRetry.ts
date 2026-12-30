import { submittedLinkOf } from "./offerInput";

/** L'assistant était indisponible ou en panne : la même lecture peut réussir. */
const PASSING_READING_CODES = ["AI_UNAVAILABLE", "AI_FAILED"];

/**
 * Une lecture en échec ne se relance d'elle-même que pour un lien encore connu
 * et une panne passagère ; sinon `null`, et les autres façons d'ajouter l'offre.
 */
export const offerLinkToRetry = (
  offer: { source: string; errorCode: string | null },
  navigationState: unknown,
): string | null =>
  offer.source === "link" &&
  PASSING_READING_CODES.includes(offer.errorCode ?? "AI_FAILED")
    ? submittedLinkOf(navigationState)
    : null;
