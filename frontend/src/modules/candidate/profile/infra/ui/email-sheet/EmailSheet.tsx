import { useId } from "react";

import { ActionError } from "@/components/feedback/ActionError";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Field, FieldError, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { authErrorMessage } from "@/modules/auth/infra/ui/authErrorMessage";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { useEmailSheet } from "./useEmailSheet";

interface EmailSheetProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  /** Adresse en attente de confirmation, proposée pour renvoyer le lien. */
  pendingEmail: string | null;
}

/**
 * UC-008 (E20) : saisir son e-mail ; un lien de confirmation lui est envoyé.
 * Renvoyer le lien, ou changer l'adresse en attente, passe par le même écran (A5).
 */
export function EmailSheet({
  open,
  onOpenChange,
  pendingEmail,
}: EmailSheetProps) {
  const { formatMessage } = useI18n();
  const sheet = useEmailSheet(pendingEmail);
  const ids = { email: useId(), error: useId() };

  const errorMessage = (error: ErrorState) =>
    error.kind === "rateLimited"
      ? formatMessage({ id: "pages.profile.emailSheet.tooMany" })
      : authErrorMessage(error, formatMessage);

  return (
    <Sheet open={open} onOpenChange={onOpenChange}>
      <SheetContent side="bottom" className="mx-auto max-w-2xl rounded-t-2xl">
        <SheetHeader>
          <SheetTitle>
            {formatMessage({ id: "pages.profile.emailSheet.title" })}
          </SheetTitle>
          <SheetDescription>
            {formatMessage({ id: "pages.profile.emailSheet.description" })}
          </SheetDescription>
        </SheetHeader>

        <form
          noValidate
          onSubmit={sheet.submit}
          className="flex flex-col gap-4 px-4 pb-6"
        >
          <ActionError
            message={sheet.error && errorMessage(sheet.error)}
            onRetry={sheet.retry}
          />
          {sheet.sentTo && (
            <Alert role="status">
              <AlertDescription>
                {formatMessage({
                  id: "pages.profile.emailSheet.sent",
                  values: { email: sheet.sentTo },
                })}
              </AlertDescription>
            </Alert>
          )}

          <Field data-invalid={sheet.invalid || undefined}>
            <FieldLabel htmlFor={ids.email}>
              {formatMessage({ id: "pages.profile.emailSheet.label" })}
            </FieldLabel>
            <Input
              id={ids.email}
              type="email"
              inputMode="email"
              autoComplete="email"
              maxLength={sheet.maxLength}
              value={sheet.email}
              onChange={(event) => sheet.setEmail(event.target.value)}
              aria-invalid={sheet.invalid || undefined}
              aria-describedby={sheet.invalid ? ids.error : undefined}
            />
            {sheet.invalid && (
              <FieldError id={ids.error}>
                {formatMessage({ id: "pages.profile.emailSheet.invalid" })}
              </FieldError>
            )}
          </Field>

          <Button
            pendingLabel={
              sheet.pending && formatMessage({ id: "loading.send" })
            }
            type="submit"
            size="lg"
            disabled={sheet.pending}
          >
            {formatMessage({ id: "pages.profile.emailSheet.submit" })}
          </Button>
        </form>
      </SheetContent>
    </Sheet>
  );
}
