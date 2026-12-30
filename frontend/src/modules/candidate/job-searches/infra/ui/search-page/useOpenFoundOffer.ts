import { useState } from "react";
import { useNavigate } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import type { FoundOffer } from "../../../models/JobSearch";
import { openFoundOfferAsync } from "../../../usecases/open-found-offer/OpenFoundOfferAsync";

/**
 * R8, R9 : toucher une offre l'ajoute à ses offres puis l'ouvre. Une annonce
 * très courte passe d'abord par une feuille qui le dit.
 */
export function useOpenFoundOffer(searchId: string) {
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const [shortOffer, setShortOffer] = useState<FoundOffer | null>(null);
  const [openingId, setOpeningId] = useState<string | null>(null);
  const [failed, setFailed] = useState<{
    resultId: string;
    error: ErrorState;
  } | null>(null);

  const open = async (resultId: string) => {
    setShortOffer(null);
    setFailed(null);
    setOpeningId(resultId);
    const result = await dispatch(openFoundOfferAsync({ searchId, resultId }));
    setOpeningId(null);
    if (openFoundOfferAsync.fulfilled.match(result))
      void navigate(candidatePaths.offer(result.payload.offerId));
    else setFailed({ resultId, error: result.payload ?? { kind: "unknown" } });
  };

  return {
    shortOffer,
    openingId,
    error: failed?.error ?? null,
    retry:
      failed && canRetry(failed.error)
        ? () => void open(failed.resultId)
        : undefined,
    choose: (offer: FoundOffer) => {
      if (openingId) return;
      if (offer.isShort && !offer.isOpened) setShortOffer(offer);
      else void open(offer.id);
    },
    closeShort: () => setShortOffer(null),
    continueShort: () => {
      if (shortOffer) void open(shortOffer.id);
    },
  };
}
