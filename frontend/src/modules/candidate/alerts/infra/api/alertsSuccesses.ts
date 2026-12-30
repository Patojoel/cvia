import {
  announceWhen,
  type SuccessAnnouncement,
} from "@/app/store/announce-when";

import { deleteJobAlertAsync } from "../../usecases/delete-job-alert/DeleteJobAlertAsync";
import { enablePushAsync } from "../../usecases/enable-push/EnablePushAsync";
import { saveJobAlertAsync } from "../../usecases/save-job-alert/SaveJobAlertAsync";
import { setDeadlineRemindersAsync } from "../../usecases/set-deadline-reminders/SetDeadlineRemindersAsync";

/** Ce que chaque écriture réussie annonce ; les autres ne disent rien. */
export const alertsSuccesses: readonly SuccessAnnouncement[] = [
  announceWhen(deleteJobAlertAsync, "success.alertStopped"),
  announceWhen(enablePushAsync, (_command, { outcome }) =>
    outcome === "on" ? "success.pushEnabled" : null,
  ),
  announceWhen(saveJobAlertAsync, "success.alertSaved"),
  announceWhen(setDeadlineRemindersAsync, ({ remindsDeadlines }) =>
    remindsDeadlines ? "success.remindersOn" : "success.remindersOff",
  ),
];
