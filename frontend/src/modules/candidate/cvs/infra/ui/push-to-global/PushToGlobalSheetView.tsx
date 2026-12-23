import { ArrowUpFromLineIcon, XIcon } from "lucide-react";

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
import { Spinner } from "@/components/ui/spinner";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { PushToGlobalBehavior } from "./usePushToGlobal";

/** UC-066 : remonter au CV global, case par case, ce que le CV adapté a en plus. */
export function PushToGlobalSheetView({
  push,
}: {
  push: PushToGlobalBehavior;
}) {
  const { formatMessage } = useI18n();
  return (
    <Sheet
      open={push.isOpen}
      onOpenChange={(open) => {
        if (!open) push.close();
      }}
    >
      <SheetContent side="bottom" className="mx-auto max-w-2xl rounded-t-2xl">
        <SheetHeader>
          <SheetTitle>{formatMessage({ id: "cvs.push.title" })}</SheetTitle>
          <SheetDescription>
            {formatMessage({ id: "cvs.push.text" })}
          </SheetDescription>
        </SheetHeader>
        <div className="flex max-h-[60vh] flex-col gap-3 overflow-y-auto px-4 pb-6">
          <ul className="flex flex-col divide-y rounded-xl border">
            {push.rows.map((row) => (
              <li key={row.key}>
                <label className="flex min-h-14 items-center gap-3 px-3 py-2 text-sm">
                  <Checkbox
                    checked={row.checked}
                    onCheckedChange={() => push.toggle(row.key)}
                  />
                  <span className="flex flex-col">
                    <span className="font-medium">{row.label}</span>
                    <span className="text-muted-foreground">
                      {formatMessage({ id: `cvs.push.section.${row.section}` })}
                    </span>
                  </span>
                </label>
              </li>
            ))}
          </ul>
          {push.errorMessage && (
            <Alert variant="destructive">
              <AlertDescription>{push.errorMessage}</AlertDescription>
            </Alert>
          )}
          <Button
            size="lg"
            disabled={push.count === 0 || push.saving}
            onClick={push.confirm}
          >
            {push.saving ? (
              <Spinner />
            ) : (
              <ArrowUpFromLineIcon aria-hidden="true" />
            )}
            {formatMessage({
              id: "cvs.push.confirm",
              values: { count: push.count },
            })}
          </Button>
          <Button size="lg" variant="outline" onClick={push.close}>
            <XIcon aria-hidden="true" />
            {formatMessage({ id: "cvs.push.skip" })}
          </Button>
        </div>
      </SheetContent>
    </Sheet>
  );
}
