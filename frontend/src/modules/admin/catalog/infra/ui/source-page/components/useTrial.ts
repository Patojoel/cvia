import { useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import { generateUuid } from "@/shared/utils/generateUuid";

import { useAdminWrite } from "../../../../../components/useAdminWrite";
import type { SourceControl } from "../../../../models/SourceControl";
import { canTry, trialOutcome } from "../../../../models/SourceTrial";
import { changeSourceAccessAsync } from "../../../../usecases/change-source-access/ChangeSourceAccessAsync";
import { trySourceAsync } from "../../../../usecases/try-source/TrySourceAsync";

/** UC-119 R10 : essayer la lecture du site, puis garder le filtre proposé. */
export function useTrial(source: SourceControl) {
  const dispatch = useAppDispatch();
  const trial = useAdminWrite();
  const filter = useAdminWrite();
  // La même tant que la demande n'a pas abouti : un renvoi ne lit pas le site deux fois.
  const [idempotencyKey, setKey] = useState(generateUuid);
  const suggested = source.lastTrial?.suggestedLinkFilter ?? null;
  const outcome = trialOutcome(source);

  const start = async () => {
    const isAsked = await trial.run(() =>
      dispatch(
        trySourceAsync({ sourceId: source.id, idempotencyKey }),
      ).unwrap(),
    );
    if (isAsked) setKey(generateUuid());
  };

  const keepFilter = () =>
    void filter.run(() =>
      dispatch(
        changeSourceAccessAsync({
          sourceId: source.id,
          version: source.version,
          access: { ...source.access, linkFilter: suggested },
        }),
      ).unwrap(),
    );

  return {
    outcome,
    trial: source.lastTrial,
    canTry: canTry(source),
    isStarting: trial.isSubmitting,
    error: trial.error,
    start: () => void start(),
    suggestedFilter:
      outcome === "read" && !source.access.linkFilter ? suggested : null,
    isKeepingFilter: filter.isSubmitting,
    filterError: filter.error,
    keepFilter,
  };
}
