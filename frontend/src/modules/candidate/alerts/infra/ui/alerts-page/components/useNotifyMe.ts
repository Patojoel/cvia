import { useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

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
  const [justEnabled, setJustEnabled] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  // 4. Lectures
  const device = useGetThisDeviceQuery(undefined, {
    refetchOnMountOrArgChange: true,
  }).data;

  // 6. Actions
  const enable = async (publicKey: string) => {
    setIsEnabling(true);
    setErrorMessage(null);
    const result = await dispatch(enablePushAsync({ publicKey }));
    setIsEnabling(false);
    if (enablePushAsync.fulfilled.match(result))
      setJustEnabled(result.payload.outcome === "on");
    else
      setErrorMessage(
        result.payload?.code
          ? alertsErrorMessage(result.payload, formatMessage)
          : formatMessage({ id: "alerts.notify.failed" }),
      );
  };
  const toggleReminders = async (remindsDeadlines: boolean) => {
    setErrorMessage(null);
    const result = await dispatch(
      setDeadlineRemindersAsync({ remindsDeadlines }),
    );
    if (setDeadlineRemindersAsync.rejected.match(result))
      setErrorMessage(
        alertsErrorMessage(
          result.payload ?? { kind: "unknown" },
          formatMessage,
        ),
      );
  };

  // 7. Contrat rendu à la vue
  return {
    push: device ? pushOffer(settings, device) : ("hidden" as const),
    isEnabling,
    justEnabled,
    errorMessage,
    needsEmail: needsEmail(settings),
    remindsDeadlines: settings.remindsDeadlines,
    profileHref: candidatePaths.profile,
    enable: () => {
      if (settings.pushPublicKey) void enable(settings.pushPublicKey);
    },
    toggleReminders: (on: boolean) => void toggleReminders(on),
  };
}

export type NotifyMeBehavior = ReturnType<typeof useNotifyMe>;
