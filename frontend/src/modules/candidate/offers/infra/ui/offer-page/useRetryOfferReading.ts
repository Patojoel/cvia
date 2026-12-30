import { useRef, useState } from "react";
import { useLocation, useNavigate } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import type { JobOffer } from "../../../models/JobOffer";
import { offerLinkToRetry } from "../../../models/offerRetry";
import { submitJobOfferAsync } from "../../../usecases/submit-job-offer/SubmitJobOfferAsync";
import { offersErrorMessage } from "../offersErrorMessage";

/**
 * Une lecture échouée sur une panne : le même lien repart avec un nouvel id,
 * puis le nouvel écran s'ouvre à la place de celui-ci.
 */
export function useRetryOfferReading(offer: JobOffer | undefined) {
  // 1. Contexte
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const location = useLocation();
  const { formatMessage } = useI18n();

  // 3. État local : le même nouvel id tant que le renvoi n'a pas abouti.
  const attempt = useRef<{ from: string; newId: string } | null>(null);
  const [pending, setPending] = useState(false);
  const [failed, setFailed] = useState<{
    offerId: string;
    error: ErrorState;
  } | null>(null);

  // 5. Dérivées
  const link =
    offer?.status === "failed" ? offerLinkToRetry(offer, location.state) : null;
  const error = failed && failed.offerId === offer?.id ? failed.error : null;

  // 6. Actions
  const resend = async (offerId: string, url: string) => {
    if (attempt.current?.from !== offerId)
      attempt.current = { from: offerId, newId: generateUuid() };
    const { newId } = attempt.current;
    setPending(true);
    setFailed(null);
    const result = await dispatch(
      submitJobOfferAsync({ offerId: newId, source: "link", url }),
    );
    setPending(false);
    if (submitJobOfferAsync.fulfilled.match(result)) {
      attempt.current = null;
      void navigate(candidatePaths.offer(result.payload.offerId), {
        replace: true,
        state: { link: url },
      });
    } else setFailed({ offerId, error: result.payload ?? { kind: "unknown" } });
  };

  // 7. Contrat rendu à la vue
  return {
    pending,
    errorMessage: error ? offersErrorMessage(error, formatMessage) : null,
    retry:
      offer && link && (!error || canRetry(error))
        ? () => void resend(offer.id, link)
        : undefined,
  };
}

export type RetryOfferReadingBehavior = ReturnType<typeof useRetryOfferReading>;
