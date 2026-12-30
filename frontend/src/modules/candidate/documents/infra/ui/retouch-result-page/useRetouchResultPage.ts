import { useState } from "react";
import { useNavigate } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { useGetMyGlobalCvQuery } from "@/modules/candidate/cvs/infra/api/cvsApi";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { photoVersion, RETOUCH_COST } from "../../../models/CvPhoto";
import { chooseCvPhotoAsync } from "../../../usecases/choose-cv-photo/ChooseCvPhotoAsync";
import { useGetMyCvPhotoQuery } from "../../api/documentsApi";
import { useCvPaperSettings } from "../components/useCvPaperSettings";
import { documentsErrorMessage } from "../documentsErrorMessage";

/**
 * UC-046 R7 : la photo retouchée déjà posée sur le CV, et l'originale en un
 * toucher ; le candidat garde celle qu'il voit. L'originale reste toujours.
 */
export function useRetouchResultPage() {
  // 1. Paramètres et outils
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { formatMessage } = useI18n();

  // 2. Lectures
  const query = useGetMyCvPhotoQuery(undefined, {
    refetchOnMountOrArgChange: true,
  });
  const photo = query.data ?? null;
  const cvQuery = useGetMyGlobalCvQuery();
  const paper = useCvPaperSettings();

  // 3. État local : la photo regardée sur le CV.
  const [shown, setShown] = useState<"original" | "retouched">("retouched");
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  // 5. Actions
  const choose = async (retouched: boolean) => {
    setPending(true);
    setError(null);
    const result = await dispatch(chooseCvPhotoAsync({ retouched }));
    setPending(false);
    if (chooseCvPhotoAsync.fulfilled.match(result)) {
      void navigate(candidatePaths.globalCv, { replace: true });
    } else {
      setError(result.payload ?? { kind: "unknown" });
    }
  };

  // 7. Contrat rendu à la vue
  return {
    isLoading: query.isLoading,
    isError: query.isError,
    queryError: query.error,
    isRetrying: query.isFetching,
    retry: () => void query.refetch(),
    version: photo?.hasRetouch ? photoVersion(photo) : null,
    cost: RETOUCH_COST,
    back: () => void navigate(candidatePaths.cvPhotoEdit, { replace: true }),
    document: cvQuery.data?.document,
    // La photo s'affiche pour comparer, même si la mise en page la cache.
    options: paper.options ? { ...paper.options, showPhoto: true } : null,
    style: paper.style,
    shown,
    show: (value: string) =>
      setShown(value === "original" ? "original" : "retouched"),
    pending,
    errorMessage: error ? documentsErrorMessage(error, formatMessage) : null,
    keepShown: () => void choose(shown === "retouched"),
    retryAction:
      error && canRetry(error)
        ? () => void choose(shown === "retouched")
        : undefined,
  };
}

export type RetouchResultPageBehavior = ReturnType<typeof useRetouchResultPage>;
