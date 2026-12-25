import { useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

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
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  const confirm = async () => {
    if (!target) return;
    setIsDeleting(true);
    setErrorMessage(null);
    const result = await dispatch(deleteJobAlertAsync({ alertId: target.id }));
    setIsDeleting(false);
    if (deleteJobAlertAsync.fulfilled.match(result)) setTarget(null);
    else
      setErrorMessage(
        alertsErrorMessage(
          result.payload ?? { kind: "unknown" },
          formatMessage,
        ),
      );
  };

  return {
    target,
    isDeleting,
    errorMessage,
    request: (alert: { id: string; job: string }) => {
      setErrorMessage(null);
      setTarget(alert);
    },
    cancel: () => setTarget(null),
    confirm: () => void confirm(),
  };
}

export type DeleteAlertBehavior = ReturnType<typeof useDeleteAlert>;
