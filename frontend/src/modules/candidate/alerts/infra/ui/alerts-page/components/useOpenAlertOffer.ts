import { useState } from "react";
import { useNavigate } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { candidatePaths } from "../../../../../routes/candidateRoutes";
import { openAlertOfferAsync } from "../../../../usecases/open-alert-offer/OpenAlertOfferAsync";
import { alertsErrorMessage } from "../../alertsErrorMessage";

/** « Adapter mon CV » : l'offre est ajoutée à ses offres, puis ouverte. */
export function useOpenAlertOffer() {
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { formatMessage } = useI18n();
  const [openingId, setOpeningId] = useState<string | null>(null);
  const [failed, setFailed] = useState<{
    alertOfferId: string;
    error: ErrorState;
  } | null>(null);

  const open = async (alertOfferId: string) => {
    if (openingId) return;
    setFailed(null);
    setOpeningId(alertOfferId);
    const result = await dispatch(openAlertOfferAsync({ alertOfferId }));
    setOpeningId(null);
    if (openAlertOfferAsync.fulfilled.match(result))
      void navigate(candidatePaths.offer(result.payload.offerId));
    else
      setFailed({
        alertOfferId,
        error: result.payload ?? { kind: "unknown" },
      });
  };

  return {
    openingId,
    errorMessage: failed
      ? alertsErrorMessage(failed.error, formatMessage)
      : null,
    retry:
      failed && canRetry(failed.error)
        ? () => void open(failed.alertOfferId)
        : undefined,
    open: (alertOfferId: string) => void open(alertOfferId),
  };
}

export type OpenAlertOfferBehavior = ReturnType<typeof useOpenAlertOffer>;
