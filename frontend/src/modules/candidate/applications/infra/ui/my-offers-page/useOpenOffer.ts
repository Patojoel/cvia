import { useState } from "react";
import { useNavigate } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { openAlertOfferAsync } from "../../../../alerts/usecases/open-alert-offer/OpenAlertOfferAsync";
import { openFoundOfferAsync } from "../../../../job-searches/usecases/open-found-offer/OpenFoundOfferAsync";
import { candidatePaths } from "../../../../routes/candidateRoutes";
import type { MyOffer } from "../../../models/MyOffer";

/**
 * « Postuler » sur une offre jamais ouverte : elle est d'abord ajoutée à ses
 * offres (gratuit, même id), puis sa fiche s'affiche pendant qu'elle se lit.
 */
export function useOpenOffer() {
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const [openingId, setOpeningId] = useState<string | null>(null);
  const [error, setError] = useState<ErrorState | null>(null);

  const open = async ({ id, origin, searchId }: MyOffer) => {
    if (openingId) return;
    setError(null);
    setOpeningId(id);
    try {
      // Deux écritures selon la provenance, une seule suite : l'offre ouverte.
      await (origin === "alert"
        ? dispatch(openAlertOfferAsync({ alertOfferId: id })).unwrap()
        : dispatch(
            openFoundOfferAsync({ searchId: searchId ?? "", resultId: id }),
          ).unwrap());
      void navigate(candidatePaths.offer(id));
    } catch (refusal) {
      setError(refusal as ErrorState);
    } finally {
      setOpeningId(null);
    }
  };

  return { openingId, error, open: (offer: MyOffer) => void open(offer) };
}
