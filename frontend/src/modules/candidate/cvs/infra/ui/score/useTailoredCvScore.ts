import { skipToken } from "@reduxjs/toolkit/query";
import { useCallback } from "react";

import { useAppDispatch } from "@/app/store/hooks";

import { scorePhase, scorePollingInterval } from "../../../models/scores";
import { requestTailoredCvScoreAsync } from "../../../usecases/request-tailored-cv-score/RequestTailoredCvScoreAsync";
import {
  tailoredCvsApi,
  useGetMyTailoredCvScoreQuery,
} from "../../api/tailoredCvsApi";
import { useScoreRequest } from "./useScoreRequest";

/** UC-094 : le score d'un CV adapté prêt, demandé seul puis suivi. */
export function useTailoredCvScore(tailoredCvId: string, isReady: boolean) {
  // 1. Paramètres et outils
  const dispatch = useAppDispatch();

  // 2. Lectures
  const cached =
    tailoredCvsApi.endpoints.getMyTailoredCvScore.useQueryState(tailoredCvId);
  const query = useGetMyTailoredCvScoreQuery(
    isReady ? tailoredCvId : skipToken,
    {
      pollingInterval: scorePollingInterval(cached.data?.status),
      refetchOnMountOrArgChange: true,
    },
  );
  const score = query.data;

  // 5. Actions
  const send = useCallback(
    () =>
      dispatch(requestTailoredCvScoreAsync({ tailoredCvId })).then((result) =>
        requestTailoredCvScoreAsync.fulfilled.match(result)
          ? null
          : (result.payload ?? { kind: "unknown" as const }),
      ),
    [dispatch, tailoredCvId],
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
    value:
      phase === "ready"
        ? (score?.after?.value ?? null)
        : (score?.lastValue ?? null),
    before: score?.before ?? null,
    after: score?.after ?? null,
    isRetrying: request.isSending || (query.isError && query.isFetching),
    retry: () => (query.isError ? void query.refetch() : request.retry()),
  };
}

export type TailoredCvScoreBehavior = ReturnType<typeof useTailoredCvScore>;
