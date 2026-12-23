import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { candidatePaths } from "../../../../../routes/candidateRoutes";
import { matchLevel } from "../../../../models/JobOffer";
import { useGetMyJobOfferMatchQuery } from "../../../api/offersApi";
import { offersErrorMessage } from "../../offersErrorMessage";

/** UC-054 : le score gratuit, relu après une correction ou un changement du CV global. */
export function useOfferMatch(offerId: string) {
  const { formatMessage } = useI18n();
  const query = useGetMyJobOfferMatchQuery(offerId, {
    refetchOnMountOrArgChange: true,
  });
  const noGlobalCv =
    query.isError && query.error?.code === "GLOBAL_CV_NOT_FOUND";
  const match = query.data;

  return {
    isLoading: query.isLoading,
    isBusy: query.isFetching && !query.isLoading,
    // R3 : sans CV global, pas de score mais l'action suivante.
    noGlobalCv,
    globalCvHref: candidatePaths.globalCv,
    isError: query.isError && !noGlobalCv,
    errorMessage:
      query.isError && query.error && !noGlobalCv
        ? offersErrorMessage(
            "kind" in query.error ? query.error : { kind: "unknown" },
            formatMessage,
          )
        : null,
    retry: () => void query.refetch(),
    isRetrying: query.isFetching,
    match: noGlobalCv ? undefined : match,
    level: match ? matchLevel(match.score) : null,
  };
}

export type OfferMatchBehavior = ReturnType<typeof useOfferMatch>;
