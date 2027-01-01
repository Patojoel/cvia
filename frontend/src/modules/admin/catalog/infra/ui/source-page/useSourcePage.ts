import { useState } from "react";
import { useParams } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";

import { useAdminWrite } from "../../../../components/useAdminWrite";
import {
  isReadingRefused,
  openableSite,
  type SourceControl,
} from "../../../models/SourceControl";
import { trialPollingInterval } from "../../../models/SourceTrial";
import { activateSourceAsync } from "../../../usecases/activate-source/ActivateSourceAsync";
import { checkSourceRobotsAsync } from "../../../usecases/check-source-robots/CheckSourceRobotsAsync";
import { adminCatalogApi, useGetJobSourceQuery } from "../../api/catalogApi";

export type SourceForm = "access" | "terms" | "discard" | "reopen" | "stop";

/** UC-119 R6 à R11 : contrôler un site, l'essayer, l'activer, l'arrêter ou l'écarter. */
export function useSourcePage() {
  const { sourceId = "" } = useParams();
  const dispatch = useAppDispatch();
  const [form, setForm] = useState<SourceForm | null>(null);
  const robots = useAdminWrite();
  const activation = useAdminWrite();
  const cached = adminCatalogApi.endpoints.getJobSource.useQueryState(sourceId);
  const query = useGetJobSourceQuery(sourceId, {
    refetchOnMountOrArgChange: true,
    pollingInterval: trialPollingInterval(cached.currentData),
  });
  const source = query.isError ? undefined : query.currentData;

  return {
    source,
    siteLink: openableSite(source?.siteUrl ?? null),
    isDiscarded: source?.step === "discarded",
    /** R7 : la lecture est refusée, le site ne peut plus qu'être écarté. */
    isRefused: isReadingRefused(source),
    isLoading: !source && query.isFetching,
    isRefetching: query.isFetching && !!source,
    isMissing: query.isError && query.error?.code === "JOB_SOURCE_NOT_FOUND",
    isError: query.isError,
    error: query.error,
    retry: () => void query.refetch(),
    form,
    open: setForm,
    close: () => setForm(null),
    isCheckingRobots: robots.isSubmitting,
    robotsError: robots.error,
    checkRobots: () =>
      void robots.run(() =>
        dispatch(checkSourceRobotsAsync({ sourceId })).unwrap(),
      ),
    isActivating: activation.isSubmitting,
    activationError: activation.error,
    activate: () =>
      void activation.run(() =>
        dispatch(activateSourceAsync({ sourceId })).unwrap(),
      ),
  };
}

export type SourcePageBehavior = ReturnType<typeof useSourcePage>;

/** Une carte du contrôle : l'écran, et le site une fois lu. */
export type SourceCardProps = {
  page: SourcePageBehavior;
  source: SourceControl;
};
