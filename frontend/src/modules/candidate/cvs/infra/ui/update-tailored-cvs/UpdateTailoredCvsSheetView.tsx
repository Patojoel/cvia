import { RefreshCwIcon, XIcon } from "lucide-react";

import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Checkbox } from "@/components/ui/checkbox";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { UpdateTailoredCvsBehavior } from "./useUpdateTailoredCvs";

/** UC-067 : mettre à jour les CV adaptés choisis depuis le CV global enregistré. */
export function UpdateTailoredCvsSheetView({
  update,
}: {
  update: UpdateTailoredCvsBehavior;
}) {
  const { formatMessage } = useI18n();
  return (
    <Sheet
      open={update.isOpen}
      onOpenChange={(open) => {
        if (!open) update.close();
      }}
    >
      <SheetContent side="bottom" className="mx-auto max-w-2xl rounded-t-2xl">
        <SheetHeader>
          <SheetTitle>{formatMessage({ id: "cvs.updates.title" })}</SheetTitle>
          <SheetDescription>
            {formatMessage({ id: "cvs.updates.text" })}
          </SheetDescription>
        </SheetHeader>
        <div className="flex max-h-[60vh] flex-col gap-3 overflow-y-auto px-4 pb-6">
          <ul className="flex flex-col divide-y rounded-xl border">
            {update.rows.map((row) => (
              <li key={row.id}>
                <label className="flex min-h-14 items-center gap-3 px-3 py-2 text-sm">
                  <Checkbox
                    checked={row.checked}
                    onCheckedChange={() => update.toggle(row.id)}
                  />
                  <span className="font-medium">{row.title}</span>
                </label>
              </li>
            ))}
          </ul>
          <p className="text-xs text-muted-foreground">
            {formatMessage({ id: "cvs.updates.note" })}
          </p>
          {update.errorMessage && (
            <Alert variant="destructive">
              <AlertDescription>{update.errorMessage}</AlertDescription>
            </Alert>
          )}
          <Button
            pendingLabel={
              update.saving && formatMessage({ id: "loading.update" })
            }
            size="lg"
            disabled={update.count === 0 || update.saving}
            onClick={update.confirm}
          >
            <RefreshCwIcon aria-hidden="true" />
            {formatMessage({
              id: "cvs.updates.confirm",
              values: { count: update.count },
            })}
          </Button>
          <Button size="lg" variant="outline" onClick={update.close}>
            <XIcon aria-hidden="true" />
            {formatMessage({ id: "cvs.updates.skip" })}
          </Button>
        </div>
      </SheetContent>
    </Sheet>
  );
}
