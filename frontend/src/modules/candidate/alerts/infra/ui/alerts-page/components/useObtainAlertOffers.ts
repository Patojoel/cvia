import { useRef, useState } from "react";
import { useNavigate } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

import { candidatePaths } from "../../../../../routes/candidateRoutes";
import { obtainAlertOffersAsync } from "../../../../usecases/obtain-alert-offers/ObtainAlertOffersAsync";
import { alertsErrorMessage } from "../../alertsErrorMessage";

/**
 * UC-121 A3 : prendre les autres offres du matin, puis les lire. L'id et la clé
 * restent les mêmes tant que la demande n'a pas abouti : jamais deux débits.
 */
export function useObtainAlertOffers(alertId: string, offers: number) {
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { formatMessage } = useI18n();
  const attempt = useRef<{
    offers: number;
    searchId: string;
    idempotencyKey: string;
  } | null>(null);
  const [isSending, setSending] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  const obtain = async () => {
    if (attempt.current?.offers !== offers)
      attempt.current = {
        offers,
        searchId: generateUuid(),
        idempotencyKey: generateUuid(),
      };
    setSending(true);
    setError(null);
    const result = await dispatch(
      obtainAlertOffersAsync({ alertId, ...attempt.current }),
    );
    setSending(false);
    if (obtainAlertOffersAsync.fulfilled.match(result)) {
      attempt.current = null;
      void navigate(candidatePaths.jobSearch(result.payload.searchId));
    } else setError(result.payload ?? { kind: "unknown" });
  };

  return {
    isSending,
    errorMessage: error ? alertsErrorMessage(error, formatMessage) : null,
    retry: canRetry(error) ? () => void obtain() : undefined,
    obtain: () => void obtain(),
  };
}

export type ObtainAlertOffersBehavior = ReturnType<typeof useObtainAlertOffers>;
