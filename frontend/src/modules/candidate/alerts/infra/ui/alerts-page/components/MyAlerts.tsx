import { PencilIcon, Trash2Icon } from "lucide-react";
import { Link } from "react-router-dom";

import { ActionError } from "@/components/feedback/ActionError";
import { Button, buttonVariants } from "@/components/ui/button";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetFooter,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { AlertsPageBehavior } from "../useAlertsPage";
import { useDeleteAlert } from "./useDeleteAlert";

/** « Mes alertes » : modifier ou arrêter. */
export function MyAlerts({ page }: { page: AlertsPageBehavior }) {
  const { formatMessage } = useI18n();
  const removal = useDeleteAlert();

  return (
    <section aria-labelledby="my-alerts" className="flex flex-col gap-3">
      <h2 id="my-alerts" className="px-1 text-base font-semibold">
        {formatMessage({ id: "alerts.mine.heading" })}
      </h2>
      <ul className="surface px-3">
        {page.alerts.map((alert) => (
          <li
            key={alert.id}
            className="flex flex-col gap-1 py-3 not-last:border-b"
          >
            <p className="font-semibold wrap-anywhere">{alert.job}</p>
            <p className="text-[0.8125rem] text-muted-foreground">
              {alert.detail}
            </p>
            {alert.isWaiting && (
              <p className="text-[0.8125rem] font-medium text-warning">
                {formatMessage({ id: "alerts.mine.waiting" })}
              </p>
            )}
            <div className="flex flex-wrap gap-2 pt-1">
              <Link
                to={alert.href}
                className={buttonVariants({
                  variant: "outline",
                  className: "min-h-11",
                })}
              >
                <PencilIcon aria-hidden="true" />
                {formatMessage({ id: "alerts.mine.edit" })}
              </Link>
              <Button
                variant="ghost"
                className="min-h-11 text-destructive"
                onClick={() => removal.request(alert)}
              >
                <Trash2Icon aria-hidden="true" />
                {formatMessage({ id: "alerts.mine.stop" })}
              </Button>
            </div>
          </li>
        ))}
      </ul>
      {!page.canAdd && (
        <p className="px-1 text-sm text-muted-foreground">
          {formatMessage({
            id: "alerts.mine.full",
            values: { max: page.maxAlerts },
          })}
        </p>
      )}

      <Sheet
        open={removal.target !== null}
        onOpenChange={(open) => !open && removal.cancel()}
      >
        <SheetContent side="bottom" className="max-h-[85dvh] overflow-y-auto">
          <SheetHeader className="p-3 pr-14">
            <SheetTitle>
              {formatMessage({
                id: "alerts.stop.title",
                values: { job: removal.target?.job ?? "" },
              })}
            </SheetTitle>
            <SheetDescription>
              {formatMessage({ id: "alerts.stop.body" })}
            </SheetDescription>
          </SheetHeader>
          <SheetFooter className="p-3">
            <ActionError
              message={removal.errorMessage}
              onRetry={removal.retry}
            />
            <Button
              size="lg"
              variant="destructive"
              pendingLabel={
                removal.isDeleting && formatMessage({ id: "loading.alertStop" })
              }
              onClick={removal.confirm}
            >
              {formatMessage({ id: "alerts.stop.confirm" })}
            </Button>
            <Button variant="ghost" onClick={removal.cancel}>
              {formatMessage({ id: "alerts.stop.keep" })}
            </Button>
          </SheetFooter>
        </SheetContent>
      </Sheet>
    </section>
  );
}
