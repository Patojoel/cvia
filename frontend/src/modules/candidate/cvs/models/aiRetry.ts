import { tailorCost, type LetterTone } from "./CoverLetter";
import type { TailoredCv, TailorLanguage } from "./TailoredCv";
import { TRANSLATION_COST } from "./translation";

/** Une demande payante à l'IA : des ids et une langue, jamais de texte. */
export type AiRequest =
  | {
      kind: "translation";
      /** `null` : le CV global. */
      sourceCvId: string | null;
      language: TailorLanguage;
    }
  | {
      kind: "tailoring";
      offerId: string;
      language: TailorLanguage;
      letterTone?: LetterTone;
    };

/**
 * Ce que « Réessayer » redemande après l'échec d'un CV adapté ou d'une
 * traduction. L'API n'a plus la demande d'origine : sans celle gardée sur
 * l'appareil, une adaptation repart avec son offre et la langue par défaut ;
 * une traduction ne se devine pas (`null`).
 */
export const tailoredRetryRequest = (
  cv: Pick<TailoredCv, "isTranslation" | "offerId">,
  kept: AiRequest | null,
  fallbackLanguage: TailorLanguage,
): AiRequest | null => {
  const wanted = cv.isTranslation ? "translation" : "tailoring";
  if (kept?.kind === wanted) return kept;
  return !cv.isTranslation && cv.offerId
    ? { kind: "tailoring", offerId: cv.offerId, language: fallbackLanguage }
    : null;
};

export const aiRequestCost = (request: AiRequest): number =>
  request.kind === "translation"
    ? TRANSLATION_COST
    : tailorCost(request.letterTone !== undefined);
