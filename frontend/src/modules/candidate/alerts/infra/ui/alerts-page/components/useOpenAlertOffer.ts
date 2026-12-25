import { useState } from "react";
import { useNavigate } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { candidatePaths } from "../../../../../routes/candidateRoutes";
import { openAlertOfferAsync } from "../../../../usecases/open-alert-offer/OpenAlertOfferAsync";
import { alertsErrorMessage } from "../../alertsErrorMessage";

/** « Adapter mon CV » : l'offre est ajoutée à ses offres, puis ouverte. */
export function useOpenAlertOffer() {
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { formatMessage } = useI18n();
  const [openingId, setOpeningId] = useState<string | null>(null);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  const open = async (alertOfferId: string) => {
    if (openingId) return;
    setErrorMessage(null);
    setOpeningId(alertOfferId);
    const result = await dispatch(openAlertOfferAsync({ alertOfferId }));
    setOpeningId(null);
    if (openAlertOfferAsync.fulfilled.match(result))
      void navigate(candidatePaths.offer(result.payload.offerId));
    else
      setErrorMessage(
        alertsErrorMessage(
          result.payload ?? { kind: "unknown" },
          formatMessage,
        ),
      );
  };

  return {
    openingId,
    errorMessage,
    open: (alertOfferId: string) => void open(alertOfferId),
  };
}

export type OpenAlertOfferBehavior = ReturnType<typeof useOpenAlertOffer>;
