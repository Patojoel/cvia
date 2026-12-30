import { useState } from "react";

import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useGetMyCreditsQuery } from "@/modules/candidate/credits/infra/api/creditsApi";
import { canRetry } from "@/shared/errors/canRetry";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import {
  isLetterTone,
  tailorCost,
  type LetterTone,
} from "../../../models/CoverLetter";
import { hasCvForOffer, type TailorLanguage } from "../../../models/TailoredCv";
import { useListMyTailoredCvsQuery } from "../../api/tailoredCvsApi";
import { cvsErrorMessage } from "../cvsErrorMessage";
import { useOfferComparison } from "./useOfferComparison";
import { useRequestTailoredCv } from "./useRequestTailoredCv";

/**
 * UC-068, UC-060 : depuis l'offre prête, ce qu'elle demande face au CV, puis
 * répondre aux questions ou adapter (3 crédits, réservés au lancement, rendus
 * en cas d'échec). La langue est celle de l'offre par défaut (R7) ; un second
 * CV pour la même offre est permis, mais annoncé (R10). UC-062 R2 : avec la
 * lettre, 4 crédits en tout. Sans CV global, la création gratuite (UC-038).
 */
export function useTailorOffer(
  offerId: string,
  offerLanguage: TailorLanguage,
  options?: { fromApply?: boolean },
) {
  // 1. Paramètres et outils
  const { formatMessage } = useI18n();
  const comparison = useOfferComparison(offerId);
  const { request, sending, error } = useRequestTailoredCv(offerId, options);

  // 2. Lectures
  const creditsQuery = useGetMyCreditsQuery();
  const listQuery = useListMyTailoredCvsQuery();

  // 3. État local
  const [language, setLanguage] = useState<TailorLanguage>(offerLanguage);
  const [withLetter, setWithLetter] = useState(false);
  const [letterTone, setLetterTone] = useState<LetterTone>("formal");

  // 4. Valeurs dérivées
  const balance = creditsQuery.data?.balance;
  const cost = tailorCost(withLetter);
  const chosenTone = withLetter ? letterTone : undefined;

  // 7. Contrat rendu à la vue
  return {
    comparison,
    cost,
    /** Ce que la lettre ajoute au prix du CV seul. */
    letterCost: tailorCost(true) - tailorCost(false),
    language,
    withLetter,
    setWithLetter,
    letterTone,
    selectLetterTone: (value: string) => {
      if (isLetterTone(value)) setLetterTone(value);
    },
    hasNoGlobalCv: comparison.state === "noGlobalCv",
    isComparing: comparison.state === "comparing",
    guidedHref: candidatePaths.cvGuidedForOffer(offerId),
    globalCvHref: candidatePaths.globalCv,
    /** R9 : sans score, postuler avec le CV global reste possible. */
    applyGlobalHref: candidatePaths.apply(offerId, null),
    questionsHref: candidatePaths.offerQuestions(offerId, {
      language,
      letterTone: chosenTone,
    }),
    otherOfferHref: candidatePaths.newOffer,
    selectLanguage: (value: string) =>
      setLanguage(value === "en" ? "en" : "fr"),
    balance: balance ?? null,
    canAfford: (balance ?? 0) >= cost,
    alreadyTailored: hasCvForOffer(listQuery.data, offerId),
    sending,
    errorMessage: error ? cvsErrorMessage(error, formatMessage) : null,
    generate: () => void request(language, chosenTone),
    /** Avec la langue et la lettre choisies à l'écran maintenant. */
    retryAction:
      error && canRetry(error)
        ? () => void request(language, chosenTone)
        : undefined,
  };
}

export type TailorOfferBehavior = ReturnType<typeof useTailorOffer>;
