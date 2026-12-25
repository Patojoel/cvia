import { useCallback } from "react";

import { useAppDispatch } from "@/app/store/hooks";

import { scorePhase, scorePollingInterval } from "../../../models/scores";
import { requestGlobalCvScoreAsync } from "../../../usecases/request-global-cv-score/RequestGlobalCvScoreAsync";
import { cvsApi, useGetMyGlobalCvScoreQuery } from "../../api/cvsApi";
import { useScoreRequest } from "./useScoreRequest";

/**
 * UC-095 : la note du CV global, la même sur l'accueil, Mes CV et l'écran du CV.
 * Elle se redemande après un enregistrement (R14), jamais pendant la saisie.
 */
export function useGlobalCvScore(hasCv: boolean) {
  // 1. Paramètres et outils
  const dispatch = useAppDispatch();

  // 2. Lectures
  const cached = cvsApi.endpoints.getMyGlobalCvScore.useQueryState();
  const query = useGetMyGlobalCvScoreQuery(undefined, {
    skip: !hasCv,
    pollingInterval: scorePollingInterval(cached.data?.status),
    refetchOnMountOrArgChange: true,
  });
  const score = hasCv ? query.data : undefined;

  // 5. Actions
  const send = useCallback(
    () =>
      dispatch(requestGlobalCvScoreAsync()).then((result) =>
        requestGlobalCvScoreAsync.fulfilled.match(result)
          ? null
          : (result.payload ?? { kind: "unknown" as const }),
      ),
    [dispatch],
  );
  const request = useScoreRequest(score?.status, send);

  // 4. Valeurs dérivées
  const phase = scorePhase({
    status: score?.status,
    refusalCode: request.refusal ? (request.refusal.code ?? "") : null,
    hasError: query.isError,
  });

  // 7. Contrat rendu à la vue
  return {
    phase,
    /** `undefined` tant que rien n'est lu ; `null` : pas encore de note. */
    value:
      score === undefined && !query.isError
        ? undefined
        : ((phase === "ready" ? score?.value : score?.lastValue) ?? null),
    parts: score?.parts ?? [],
    weaknesses: score?.weaknesses ?? [],
    isRetrying: request.isSending || (query.isError && query.isFetching),
    retry: () => (query.isError ? void query.refetch() : request.retry()),
  };
}

export type GlobalCvScoreBehavior = ReturnType<typeof useGlobalCvScore>;
