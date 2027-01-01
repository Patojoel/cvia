import type { ErrorState } from "@/shared/errors/getErrorState";
import { useDebouncedValue } from "@/shared/hooks/useDebouncedValue";

import type { SearchCountQuery } from "../../../gateway/read/JobSearchesReadGateway";
import { canCount, countPhase } from "../../../models/SearchCount";
import { useCountOffersQuery } from "../../api/jobSearchesApi";

const TYPING_MS = 500;
/** Au retour sur l'écran, un compte de moins d'une minute vaut encore. */
const FRESH_SECONDS = 60;

/** UC-121 R1 : combien d'offres attendent, compté gratuitement une fois la saisie posée. */
export function useSearchCount(wanted: SearchCountQuery, isEnabled: boolean) {
  const job = useDebouncedValue(wanted.job.trim(), TYPING_MS);
  const town = useDebouncedValue(wanted.town.trim(), TYPING_MS);
  const hasJob = canCount(wanted.job);

  const query = useCountOffersQuery(
    { ...wanted, job, town },
    {
      skip: !isEnabled || !canCount(job),
      refetchOnMountOrArgChange: FRESH_SECONDS,
    },
  );

  const isTyping = job !== wanted.job.trim() || town !== wanted.town.trim();
  const isAsked = isEnabled && hasJob;
  const hasFailed = isAsked && !isTyping && query.isError;
  // Un nombre qui n'est plus celui des choix affichés tromperait.
  const count =
    isAsked && !isTyping && !hasFailed ? query.currentData : undefined;

  return {
    hasJob,
    count,
    phase: count ? countPhase(count) : null,
    isCounting: isAsked && !hasFailed && count === undefined,
    error: hasFailed ? (query.error as ErrorState) : null,
    retry: () => void query.refetch(),
    isRetrying: query.isFetching,
  };
}

export type SearchCountBehavior = ReturnType<typeof useSearchCount>;
