import { useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { candidatePaths } from "../../../../../routes/candidateRoutes";
import {
  needsEmail,
  pushOffer,
  type NotificationSettings,
} from "../../../../models/Alert";
import { enablePushAsync } from "../../../../usecases/enable-push/EnablePushAsync";
import { setDeadlineRemindersAsync } from "../../../../usecases/set-deadline-reminders/SetDeadlineRemindersAsync";
import { useGetThisDeviceQuery } from "../../../api/alertsApi";
import { alertsErrorMessage } from "../../alertsErrorMessage";

/** UC-104 : être prévenu sur ce téléphone, et les rappels de date limite. */
export function useNotifyMe(settings: NotificationSettings) {
  // 1. Contexte
  const dispatch = useAppDispatch();
  const { formatMessage } = useI18n();

  // 3. État local
  const [isEnabling, setIsEnabling] = useState(false);
  // Quelle action a échoué : « Réessayer » refait celle-là.
  const [failed, setFailed] = useState<
    | { action: "enable"; error: ErrorState }
    | { action: "reminders"; on: boolean; error: ErrorState }
    | null
  >(null);

  // 4. Lectures
  const device = useGetThisDeviceQuery(undefined, {
    refetchOnMountOrArgChange: true,
  }).data;

  // 6. Actions
  const enable = async (publicKey: string) => {
    setIsEnabling(true);
    setFailed(null);
    const result = await dispatch(enablePushAsync({ publicKey }));
    setIsEnabling(false);
    if (enablePushAsync.rejected.match(result))
      setFailed({
        action: "enable",
        error: result.payload ?? { kind: "unknown" },
      });
  };
  const toggleReminders = async (remindsDeadlines: boolean) => {
    setFailed(null);
    const result = await dispatch(
      setDeadlineRemindersAsync({ remindsDeadlines }),
    );
    if (setDeadlineRemindersAsync.rejected.match(result))
      setFailed({
        action: "reminders",
        on: remindsDeadlines,
        error: result.payload ?? { kind: "unknown" },
      });
  };
  const askPush = () => {
    if (settings.pushPublicKey) void enable(settings.pushPublicKey);
  };

  // 5. Dérivées
  const push = device ? pushOffer(settings, device) : ("hidden" as const);
  const errorMessage = !failed
    ? null
    : failed.action === "enable" && !failed.error.code
      ? formatMessage({ id: "alerts.notify.failed" })
      : alertsErrorMessage(failed.error, formatMessage);
  const retry =
    !failed || !canRetry(failed.error)
      ? undefined
      : failed.action === "reminders"
        ? () => void toggleReminders(failed.on)
        : push === "ask"
          ? askPush
          : undefined;

  // 7. Contrat rendu à la vue
  return {
    push,
    isEnabling,
    errorMessage,
    retry,
    needsEmail: needsEmail(settings),
    remindsDeadlines: settings.remindsDeadlines,
    profileHref: candidatePaths.profile,
    enable: askPush,
    toggleReminders: (on: boolean) => void toggleReminders(on),
  };
}

export type NotifyMeBehavior = ReturnType<typeof useNotifyMe>;
