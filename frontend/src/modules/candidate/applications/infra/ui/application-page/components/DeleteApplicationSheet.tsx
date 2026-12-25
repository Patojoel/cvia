import { Trash2Icon, XIcon } from "lucide-react";

import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { ApplicationPageBehavior } from "../useApplicationPage";

/** UC-091 R5 : dit ce qui s'efface ici, et ce qui reste chez l'employeur. */
export function DeleteApplicationSheet({
  sheet,
  isDeleting,
  errorMessage,
}: {
  sheet: ApplicationPageBehavior["deleteSheet"];
  isDeleting: boolean;
  errorMessage: string | null;
}) {
  const { formatMessage } = useI18n();
  return (
    <Sheet open={sheet.isOpen} onOpenChange={sheet.setOpen}>
      <SheetContent side="bottom" className="mx-auto max-w-2xl rounded-t-3xl">
        <SheetHeader className="px-4 pb-3">
          <SheetTitle>
            {formatMessage({ id: "applications.detail.deleteTitle" })}
          </SheetTitle>
          <SheetDescription>
            {formatMessage({ id: "applications.detail.deleteText" })}
          </SheetDescription>
        </SheetHeader>
        <div className="flex flex-col gap-3 px-4 pb-6">
          {errorMessage && (
            <Alert variant="destructive">
              <AlertDescription>{errorMessage}</AlertDescription>
            </Alert>
          )}
          <Button
            pendingLabel={isDeleting && formatMessage({ id: "loading.delete" })}
            size="lg"
            variant="destructive"
            disabled={isDeleting}
            onClick={sheet.confirm}
          >
            <Trash2Icon aria-hidden="true" />
            {formatMessage({ id: "applications.detail.deleteConfirm" })}
          </Button>
          <Button
            size="lg"
            variant="outline"
            onClick={() => sheet.setOpen(false)}
          >
            <XIcon aria-hidden="true" />
            {formatMessage({ id: "applications.detail.deleteCancel" })}
          </Button>
        </div>
      </SheetContent>
    </Sheet>
  );
}
