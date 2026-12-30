import { useState } from "react";
import { useNavigate } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useGetMyCreditsQuery } from "@/modules/candidate/credits/infra/api/creditsApi";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import {
  canAffordRetouch,
  photoVersion,
  RETOUCH_COST,
} from "../../../models/CvPhoto";
import { requestPhotoRetouchAsync } from "../../../usecases/request-photo-retouch/RequestPhotoRetouchAsync";
import { useGetMyCvPhotoQuery } from "../../api/documentsApi";
import { documentsErrorMessage } from "../documentsErrorMessage";

/**
 * UC-046 : retoucher la photo pour 3 crédits (réservés au clic, débités à la
 * livraison, rendus en cas d'échec). La clé d'idempotence est gardée pour un
 * renvoi après coupure, et renouvelée si l'option change.
 */
export function useRetouchPage() {
  // 1. Paramètres et outils
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { formatMessage, formatNumber } = useI18n();

  // 2. Lectures
  const photoQuery = useGetMyCvPhotoQuery();
  const creditsQuery = useGetMyCreditsQuery();
  const photo = photoQuery.data ?? null;
  const balance = creditsQuery.data?.balance;

  // 3. État local
  const [attire, setAttire] = useState(true);
  const [idempotencyKey, setIdempotencyKey] = useState(generateUuid);
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  // 5. Actions
  const start = async () => {
    setPending(true);
    setError(null);
    const result = await dispatch(
      requestPhotoRetouchAsync({ attire, idempotencyKey }),
    );
    setPending(false);
    if (requestPhotoRetouchAsync.fulfilled.match(result)) {
      void navigate(candidatePaths.aiJob(result.payload.jobId));
    } else {
      setError(result.payload ?? { kind: "unknown" });
    }
  };

  // 7. Contrat rendu à la vue
  return {
    isLoading: photoQuery.isLoading,
    isError: photoQuery.isError,
    queryError: photoQuery.error,
    isRetrying: photoQuery.isFetching,
    retry: () => void photoQuery.refetch(),
    photoVersion: photo ? photoVersion(photo) : null,
    addPhoto: () =>
      void navigate(candidatePaths.cvPhotoEdit, { replace: true }),
    attire,
    toggleAttire: (checked: boolean) => {
      setAttire(checked);
      setIdempotencyKey(generateUuid());
    },
    cost: RETOUCH_COST,
    balance: balance === undefined ? null : formatNumber(balance),
    canAfford: canAffordRetouch(balance),
    pending,
    errorMessage: error ? documentsErrorMessage(error, formatMessage) : null,
    start: () => void start(),
    retryAction: error && canRetry(error) ? () => void start() : undefined,
    keep: () => void navigate(candidatePaths.cvPhotoEdit),
  };
}

export type RetouchPageBehavior = ReturnType<typeof useRetouchPage>;
