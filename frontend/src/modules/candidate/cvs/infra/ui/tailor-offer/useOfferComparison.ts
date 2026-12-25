import { useCallback, useEffect, useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { defaultCvLanguage } from "@/modules/candidate/documents/models/CvLayout";
import type { ErrorState } from "@/shared/errors/getErrorState";

import {
  comparisonPollingInterval,
  foundDemands,
  neverDemands,
  pendingDemands,
  shouldCompare,
} from "../../../models/OfferComparison";
import { offerReview } from "../../../models/scores";
import { requestOfferComparisonAsync } from "../../../usecases/request-offer-comparison/RequestOfferComparisonAsync";
import {
  tailoredCvsApi,
  useGetMyOfferComparisonQuery,
} from "../../api/tailoredCvsApi";
import { cvsErrorMessage } from "../cvsErrorMessage";

/** Le refus propre à la comparaison : il dit quand revenir. */
const DAILY_LIMIT = "OFFER_COMPARISON_DAILY_LIMIT";

/**
 * UC-068 : ce que l'offre demande face au CV. La comparaison, gratuite, se
 * lance seule la première fois et après un changement (R10). En échec, l'écran
 * dit « Score à venir » et on peut toujours adapter (R9).
 */
export function useOfferComparison(offerId: string) {
  // 1. Paramètres et outils
  const dispatch = useAppDispatch();
  const { language, formatMessage } = useI18n();

  // 2. Lectures
  const cached =
    tailoredCvsApi.endpoints.getMyOfferComparison.useQueryState(offerId);
  const query = useGetMyOfferComparisonQuery(offerId, {
    pollingInterval: comparisonPollingInterval(cached.data),
    refetchOnMountOrArgChange: true,
  });

  // 3. État local
  const [refusal, setRefusal] = useState<ErrorState | null>(null);

  // 4. Valeurs dérivées
  const comparison = query.data;
  const hasNoGlobalCv =
    query.isError && query.error?.code === "GLOBAL_CV_NOT_FOUND";
  const isUnavailable =
    refusal !== null || comparison?.status === "failed" || query.isError;
  const state = hasNoGlobalCv
    ? "noGlobalCv"
    : isUnavailable
      ? "unavailable"
      : comparison?.status === "ready"
        ? "ready"
        : "comparing";
  const mustCompare = shouldCompare(comparison);

  // 5. Actions
  const compare = useCallback(
    () =>
      dispatch(
        requestOfferComparisonAsync({
          offerId,
          language: defaultCvLanguage(language),
        }),
      ).then((result) =>
        setRefusal(
          requestOfferComparisonAsync.fulfilled.match(result)
            ? null
            : (result.payload ?? { kind: "unknown" }),
        ),
      ),
    [dispatch, offerId, language],
  );

  // 6. Effets
  useEffect(() => {
    if (mustCompare) void compare();
  }, [mustCompare, compare]);

  const ready = state === "ready" ? comparison : undefined;

  const score = ready?.score ?? null;

  // 7. Contrat rendu à la vue
  return {
    state,
    score,
    review: score ? offerReview(score) : null,
    limitMessage:
      refusal?.code === DAILY_LIMIT
        ? cvsErrorMessage(refusal, formatMessage)
        : null,
    total: ready?.demands.length ?? 0,
    found: ready ? foundDemands(ready) : [],
    pending: ready ? pendingDemands(ready) : [],
    never: ready ? neverDemands(ready) : [],
    /** R8 : prévenir avant tout débit, tant qu'il reste des questions. */
    isFar: !!ready && ready.isFar && pendingDemands(ready).length > 0,
    retry: () =>
      comparison?.status === "failed" || refusal || (ready && !score)
        ? void compare()
        : void query.refetch(),
    isRetrying: query.isFetching,
  } as const;
}

export type OfferComparisonBehavior = ReturnType<typeof useOfferComparison>;
