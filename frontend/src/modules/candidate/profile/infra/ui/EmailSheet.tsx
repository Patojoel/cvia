import { useId, useState, type FormEvent } from "react";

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
import { Spinner } from "@/components/ui/spinner";
import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { isValidEmail, normalizeEmail } from "@/modules/auth/models/email";
import { authErrorMessage } from "@/modules/auth/infra/ui/authErrorMessage";
import { requestEmailConfirmationAsync } from "@/modules/auth/usecases/request-email-confirmation/RequestEmailConfirmationAsync";
import type { ErrorState } from "@/shared/errors/getErrorState";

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
export function EmailSheet({ open, onOpenChange, pendingEmail }: EmailSheetProps) {
  const { formatMessage } = useI18n();
  const dispatch = useAppDispatch();
  const ids = { email: useId(), error: useId() };
  const [email, setEmail] = useState(pendingEmail ?? "");
  const [showErrors, setShowErrors] = useState(false);
  const [pending, setPending] = useState(false);
  const [sentTo, setSentTo] = useState<string | null>(null);
  const [serverError, setServerError] = useState<ErrorState | null>(null);

  const invalid = showErrors && !isValidEmail(email);

  const onSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setShowErrors(true);
    setServerError(null);
    setSentTo(null);
    if (!isValidEmail(email)) return;

    setPending(true);
    const result = await dispatch(requestEmailConfirmationAsync({ email }));
    setPending(false);
    if (requestEmailConfirmationAsync.fulfilled.match(result)) {
      setSentTo(normalizeEmail(email));
    } else {
      setServerError(result.payload ?? { kind: "unknown" });
    }
  };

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
          onSubmit={onSubmit}
          className="flex flex-col gap-4 px-4 pb-6"
        >
          {serverError && (
            <Alert variant="destructive">
              <AlertDescription>{errorMessage(serverError)}</AlertDescription>
            </Alert>
          )}
          {sentTo && (
            <Alert role="status">
              <AlertDescription>
                {formatMessage({
                  id: "pages.profile.emailSheet.sent",
                  values: { email: sentTo },
                })}
              </AlertDescription>
            </Alert>
          )}

          <Field data-invalid={invalid || undefined}>
            <FieldLabel htmlFor={ids.email}>
              {formatMessage({ id: "pages.profile.emailSheet.label" })}
            </FieldLabel>
            <Input
              id={ids.email}
              type="email"
              inputMode="email"
              autoComplete="email"
              maxLength={254}
              value={email}
              onChange={(event) => setEmail(event.target.value)}
              aria-invalid={invalid || undefined}
              aria-describedby={invalid ? ids.error : undefined}
            />
            {invalid && (
              <FieldError id={ids.error}>
                {formatMessage({ id: "pages.profile.emailSheet.invalid" })}
              </FieldError>
            )}
          </Field>

          <Button type="submit" size="lg" disabled={pending}>
            {pending && <Spinner aria-hidden="true" />}
            {formatMessage({ id: "pages.profile.emailSheet.submit" })}
          </Button>
        </form>
      </SheetContent>
    </Sheet>
  );
}
