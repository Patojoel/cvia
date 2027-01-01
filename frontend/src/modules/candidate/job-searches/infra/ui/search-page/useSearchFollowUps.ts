import { useRef, useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

import { rankOffersAsync } from "../../../usecases/rank-offers/RankOffersAsync";
import { searchElsewhereAsync } from "../../../usecases/search-elsewhere/SearchElsewhereAsync";

type FollowUp = "elsewhere" | "ranking";

/**
 * UC-121 R6 et R8 : ce qu'on demande après avoir reçu ses offres. La clé reste
 * la même tant que la demande n'a pas abouti : un double envoi ne réserve
 * qu'une fois.
 */
export function useSearchFollowUps(searchId: string) {
  const dispatch = useAppDispatch();
  const keys = useRef<Partial<Record<FollowUp, string>>>({});
  const [sending, setSending] = useState<FollowUp | null>(null);
  const [failed, setFailed] = useState<{
    what: FollowUp;
    error: ErrorState;
  } | null>(null);

  const ask = async (what: FollowUp) => {
    const idempotencyKey = (keys.current[what] ??= generateUuid());
    setSending(what);
    setFailed(null);
    const command = { searchId, idempotencyKey };
    const result = await dispatch(
      what === "elsewhere"
        ? searchElsewhereAsync(command)
        : rankOffersAsync(command),
    );
    setSending(null);
    if (result.meta.requestStatus === "fulfilled") delete keys.current[what];
    else
      setFailed({
        what,
        error: (result.payload as ErrorState | undefined) ?? {
          kind: "unknown",
        },
      });
  };

  return {
    sending,
    failed,
    searchElsewhere: () => void ask("elsewhere"),
    rank: () => void ask("ranking"),
  };
}
