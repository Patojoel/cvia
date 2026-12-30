import { useState } from "react";
import { useNavigate } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

import { offersErrorMessage } from "../../../../../offers/infra/ui/offersErrorMessage";
import { offerLinkProblem } from "../../../../../offers/models/offerInput";
import { submitJobOfferAsync } from "../../../../../offers/usecases/submit-job-offer/SubmitJobOfferAsync";
import { candidatePaths } from "../../../../../routes/candidateRoutes";

/**
 * Accueil : coller le lien d'une offre et l'analyser tout de suite (UC-052,
 * gratuit). Le même id est renvoyé tant que le lien ne change pas : un double
 * appui ne crée pas deux offres.
 */
export function useHomeOfferLink() {
  // 1. Paramètres et outils
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { formatMessage } = useI18n();

  // 3. État local
  const [url, setUrl] = useState("");
  const [offerId, setOfferId] = useState(generateUuid);
  const [showProblem, setShowProblem] = useState(false);
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  // 4. Valeurs dérivées
  const problem = offerLinkProblem(url);

  // 5. Actions
  const submit = async () => {
    if (pending) return;
    if (problem) {
      setShowProblem(true);
      return;
    }
    setError(null);
    setPending(true);
    const link = url.trim();
    const result = await dispatch(
      submitJobOfferAsync({ offerId, source: "link", url: link }),
    );
    setPending(false);
    if (submitJobOfferAsync.fulfilled.match(result))
      void navigate(candidatePaths.offer(result.payload.offerId), {
        state: { link },
      });
    else setError(result.payload ?? { kind: "unknown" });
  };

  // 7. Contrat rendu à la vue
  return {
    url,
    setUrl: (value: string) => {
      setUrl(value);
      setOfferId(generateUuid());
      setShowProblem(false);
      setError(null);
    },
    pending,
    submit: () => void submit(),
    errorMessage: error ? offersErrorMessage(error, formatMessage) : null,
    retry: canRetry(error) && !problem ? () => void submit() : undefined,
    /** Le lien lui-même est à corriger : rien à relancer. */
    problemMessage:
      showProblem && problem
        ? formatMessage({ id: `pages.home.link.${problem}` })
        : null,
  };
}

export type HomeOfferLinkBehavior = ReturnType<typeof useHomeOfferLink>;
