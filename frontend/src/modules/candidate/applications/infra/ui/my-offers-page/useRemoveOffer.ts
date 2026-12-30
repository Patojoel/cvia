import { useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { removeOfferAsync } from "../../../usecases/remove-offer/RemoveOfferAsync";

/** UC-113 R6 : confirmer, puis retirer tout de suite ; un refus remet la ligne. */
export function useRemoveOffer() {
  const dispatch = useAppDispatch();
  const [targetId, setTargetId] = useState<string | null>(null);
  const [error, setError] = useState<ErrorState | null>(null);

  const confirm = async () => {
    if (!targetId) return;
    setTargetId(null);
    const result = await dispatch(removeOfferAsync({ offerId: targetId }));
    if (removeOfferAsync.rejected.match(result))
      setError(result.payload ?? { kind: "unknown" });
  };

  return {
    error,
    isAsking: targetId !== null,
    ask: (offerId: string) => {
      setError(null);
      setTargetId(offerId);
    },
    cancel: () => setTargetId(null),
    confirm: () => void confirm(),
  };
}

export type RemoveOfferBehavior = ReturnType<typeof useRemoveOffer>;
