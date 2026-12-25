import { BellIcon, MailIcon } from "lucide-react";
import { useId } from "react";
import { Link } from "react-router-dom";

import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button, buttonVariants } from "@/components/ui/button";
import { Switch } from "@/components/ui/switch";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { NotificationSettings } from "../../../../models/Alert";
import { useNotifyMe } from "./useNotifyMe";

/** « Me prévenir » : la permission n'est demandée qu'au clic. */
export function NotifyCard({ settings }: { settings: NotificationSettings }) {
  const { formatMessage } = useI18n();
  const notify = useNotifyMe(settings);
  const ids = { heading: useId(), hint: useId(), reminder: useId() };

  return (
    <section
      aria-labelledby={ids.heading}
      className="surface flex flex-col gap-3 p-3 md:p-4"
    >
      <h2 id={ids.heading} className="text-base font-semibold">
        {formatMessage({ id: "alerts.notify.heading" })}
      </h2>

      {notify.push === "ask" && (
        <>
          <p id={ids.hint} className="text-sm text-muted-foreground">
            {formatMessage({ id: "alerts.notify.hint" })}
          </p>
          <Button
            variant="secondary"
            pendingLabel={
              notify.isEnabling && formatMessage({ id: "loading.pushEnable" })
            }
            aria-describedby={ids.hint}
            onClick={notify.enable}
          >
            <BellIcon aria-hidden="true" />
            {formatMessage({ id: "alerts.notify.button" })}
          </Button>
        </>
      )}
      {notify.push === "install" && (
        <p className="text-sm">
          {formatMessage({ id: "alerts.notify.install" })}
        </p>
      )}
      {notify.push === "denied" && (
        <p className="text-sm">
          {formatMessage({ id: "alerts.notify.denied" })}
        </p>
      )}
      {notify.push === "on" && notify.justEnabled && (
        <p role="status" className="text-sm font-medium text-success">
          {formatMessage({ id: "alerts.notify.on" })}
        </p>
      )}
      {notify.needsEmail && (
        <>
          <p className="text-sm">
            {formatMessage({ id: "alerts.notify.noEmail" })}
          </p>
          <Link
            to={notify.profileHref}
            className={buttonVariants({
              variant: "outline",
              className: "min-h-11",
            })}
          >
            <MailIcon aria-hidden="true" />
            {formatMessage({ id: "alerts.notify.addEmail" })}
          </Link>
        </>
      )}

      <div className="flex min-h-11 items-center justify-between gap-3">
        <label htmlFor={ids.reminder} className="text-sm font-medium">
          {formatMessage({ id: "alerts.notify.reminders" })}
        </label>
        <Switch
          id={ids.reminder}
          checked={notify.remindsDeadlines}
          onCheckedChange={notify.toggleReminders}
        />
      </div>
      {notify.errorMessage && (
        <Alert variant="destructive">
          <AlertDescription>{notify.errorMessage}</AlertDescription>
        </Alert>
      )}
    </section>
  );
}
