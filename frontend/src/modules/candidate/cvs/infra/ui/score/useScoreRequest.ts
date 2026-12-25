import { useCallback, useEffect, useRef, useState } from "react";

import type { ErrorState } from "@/shared/errors/getErrorState";

import { shouldRequestScore, type ScoreStatus } from "../../../models/scores";

/**
 * Le score se demande seul quand il manque ou que le CV a changé, une seule fois
 * par changement. `send` rend le refus, ou `null` si le calcul est lancé.
 */
export function useScoreRequest(
  status: ScoreStatus | undefined,
  send: () => Promise<ErrorState | null>,
) {
  const [refusal, setRefusal] = useState<ErrorState | null>(null);
  const [isSending, setSending] = useState(false);
  const asked = useRef(false);
  const mustRequest = shouldRequestScore(status);

  const request = useCallback(
    () =>
      send().then((result) => {
        setRefusal(result);
        setSending(false);
      }),
    [send],
  );

  useEffect(() => {
    if (!mustRequest) {
      asked.current = false;
      return;
    }
    if (asked.current) return;
    asked.current = true;
    void request();
  }, [mustRequest, request]);

  return {
    refusal,
    isSending,
    /** « Réessayer » après un échec. */
    retry: () => {
      setSending(true);
      void request();
    },
  };
}
