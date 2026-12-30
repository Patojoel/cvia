import { useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { deleteJobAlertAsync } from "../../../../usecases/delete-job-alert/DeleteJobAlertAsync";
import { alertsErrorMessage } from "../../alertsErrorMessage";

/** Arrêter une alerte, avec confirmation : la feuille reste ouverte sur erreur. */
export function useDeleteAlert() {
  const dispatch = useAppDispatch();
  const { formatMessage } = useI18n();
  const [target, setTarget] = useState<{ id: string; job: string } | null>(
    null,
  );
  const [isDeleting, setIsDeleting] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  const confirm = async () => {
    if (!target) return;
    setIsDeleting(true);
    setError(null);
    const result = await dispatch(deleteJobAlertAsync({ alertId: target.id }));
    setIsDeleting(false);
    if (deleteJobAlertAsync.fulfilled.match(result)) setTarget(null);
    else setError(result.payload ?? { kind: "unknown" });
  };

  return {
    target,
    isDeleting,
    errorMessage: error ? alertsErrorMessage(error, formatMessage) : null,
    // Seulement sous la confirmation encore ouverte.
    retry: target && canRetry(error) ? () => void confirm() : undefined,
    request: (alert: { id: string; job: string }) => {
      setError(null);
      setTarget(alert);
    },
    cancel: () => setTarget(null),
    confirm: () => void confirm(),
  };
}

export type DeleteAlertBehavior = ReturnType<typeof useDeleteAlert>;
