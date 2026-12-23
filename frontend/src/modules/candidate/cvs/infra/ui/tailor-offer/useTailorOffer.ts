import { useState } from "react";
import { useNavigate } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useGetMyCreditsQuery } from "@/modules/candidate/credits/infra/api/creditsApi";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import {
  isLetterTone,
  tailorCost,
  TAILOR_WITH_LETTER_COST,
  type LetterTone,
} from "../../../models/CoverLetter";
import { hasCvForOffer, type TailorLanguage } from "../../../models/TailoredCv";
import { requestTailoredCvAsync } from "../../../usecases/request-tailored-cv/RequestTailoredCvAsync";
import { useGetMyGlobalCvQuery } from "../../api/cvsApi";
import { useListMyTailoredCvsQuery } from "../../api/tailoredCvsApi";
import { cvsErrorMessage } from "../cvsErrorMessage";

/**
 * UC-060 : depuis l'offre prête, générer le CV adapté (3 crédits, réservés au
 * lancement, rendus en cas d'échec). La langue est celle de l'offre par
 * défaut (R7) ; un second CV pour la même offre est permis, mais annoncé (R10).
 * UC-062 R2 : « Avec la lettre » écrit aussi la lettre, 4 crédits en tout.
 * UC-063 : sans CV global, quelques questions ciblées, puis le CV (4 crédits).
 */
export function useTailorOffer(offerId: string, offerLanguage: TailorLanguage) {
  // 1. Paramètres et outils
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { formatMessage } = useI18n();

  // 2. Lectures
  const creditsQuery = useGetMyCreditsQuery();
  const listQuery = useListMyTailoredCvsQuery();
  const globalQuery = useGetMyGlobalCvQuery();

  // 3. État local : l'id et la clé restent les mêmes tant que la demande n'a pas abouti.
  const [language, setLanguage] = useState<TailorLanguage>(offerLanguage);
  const [withLetter, setWithLetter] = useState(false);
  const [letterTone, setLetterTone] = useState<LetterTone>("formal");
  const [ids] = useState(() => ({
    tailoredCvId: generateUuid(),
    idempotencyKey: generateUuid(),
  }));
  const [sending, setSending] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  // 4. Valeurs dérivées
  const balance = creditsQuery.data?.balance;
  const globalError = globalQuery.error;
  const hasNoGlobalCv =
    !!globalError && "kind" in globalError && globalError.kind === "notFound";
  const cost = hasNoGlobalCv ? TAILOR_WITH_LETTER_COST : tailorCost(withLetter);
  const canAfford = (balance ?? 0) >= cost;

  // 5. Actions
  const generate = async () => {
    setSending(true);
    setError(null);
    const result = await dispatch(
      requestTailoredCvAsync({
        ...ids,
        offerId,
        language,
        letterTone: withLetter ? letterTone : undefined,
      }),
    );
    setSending(false);
    if (requestTailoredCvAsync.fulfilled.match(result))
      void navigate(candidatePaths.tailoredCv(result.payload.tailoredCvId));
    else setError(result.payload ?? { kind: "unknown" });
  };

  // 7. Contrat rendu à la vue
  return {
    cost,
    language,
    withLetter,
    setWithLetter,
    letterTone,
    selectLetterTone: (value: string) => {
      if (isLetterTone(value)) setLetterTone(value);
    },
    hasNoGlobalCv,
    isCheckingGlobalCv: globalQuery.isLoading,
    guidedHref: candidatePaths.cvGuidedForOffer(offerId, language),
    selectLanguage: (value: string) =>
      setLanguage(value === "en" ? "en" : "fr"),
    balance: balance ?? null,
    canAfford,
    alreadyTailored: hasCvForOffer(listQuery.data, offerId),
    sending,
    errorMessage: error ? cvsErrorMessage(error, formatMessage) : null,
    creditsHref: candidatePaths.credits,
    generate: () => void generate(),
  };
}

export type TailorOfferBehavior = ReturnType<typeof useTailorOffer>;
