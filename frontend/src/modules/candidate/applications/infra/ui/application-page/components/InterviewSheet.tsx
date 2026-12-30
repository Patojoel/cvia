import { CalendarCheckIcon } from "lucide-react";
import { useId } from "react";

import { ActionError } from "@/components/feedback/ActionError";
import { Button } from "@/components/ui/button";
import { Field, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { ApplicationPageBehavior } from "../useApplicationPage";

/** La date de l'entretien, avec les roues du téléphone. */
export function InterviewSheet({
  sheet,
  isSaving,
  errorMessage,
  onRetry,
}: {
  sheet: ApplicationPageBehavior["interviewSheet"];
  isSaving: boolean;
  errorMessage: string | null;
  onRetry?: () => void;
}) {
  const { formatMessage } = useI18n();
  const id = useId();
  return (
    <Sheet open={sheet.isOpen} onOpenChange={sheet.setOpen}>
      <SheetContent side="bottom" className="mx-auto max-w-2xl rounded-t-3xl">
        <SheetHeader className="px-4 pb-3">
          <SheetTitle>
            {formatMessage({ id: "applications.interview.title" })}
          </SheetTitle>
          <SheetDescription>
            {formatMessage({ id: "applications.interview.text" })}
          </SheetDescription>
        </SheetHeader>
        <form
          className="flex flex-col gap-3 px-4 pb-6"
          onSubmit={(event) => {
            event.preventDefault();
            sheet.save();
          }}
        >
          <div className="grid grid-cols-2 gap-3">
            <Field>
              <FieldLabel htmlFor={`${id}-day`}>
                {formatMessage({ id: "applications.interview.day" })}
              </FieldLabel>
              <Input
                id={`${id}-day`}
                type="date"
                required
                value={sheet.day}
                onChange={(event) => sheet.setDay(event.target.value)}
              />
            </Field>
            <Field>
              <FieldLabel htmlFor={`${id}-time`}>
                {formatMessage({ id: "applications.interview.time" })}
              </FieldLabel>
              <Input
                id={`${id}-time`}
                type="time"
                required
                value={sheet.time}
                onChange={(event) => sheet.setTime(event.target.value)}
              />
            </Field>
          </div>
          <ActionError message={errorMessage} onRetry={onRetry} />
          <Button
            pendingLabel={isSaving && formatMessage({ id: "loading.save" })}
            type="submit"
            size="lg"
            disabled={!sheet.canSave}
          >
            <CalendarCheckIcon aria-hidden="true" />
            {formatMessage({ id: "applications.interview.save" })}
          </Button>
        </form>
      </SheetContent>
    </Sheet>
  );
}
