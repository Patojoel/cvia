import {
  CircleAlertIcon,
  MailCheckIcon,
  MailIcon,
  RotateCwIcon,
} from "lucide-react";
import { Link } from "react-router-dom";

import { Button, buttonVariants } from "@/components/ui/button";
import { Spinner } from "@/components/ui/spinner";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CANDIDATE_ROUTES } from "@/modules/candidate/routes/candidateRoutes";

import { authErrorMessage } from "../authErrorMessage";
import { useEmailConfirm } from "./useEmailConfirm";

/**
 * UC-009 : page ouverte depuis le lien reçu par e-mail, avec ou sans session
 * sur cet appareil (C1). Elle confirme l'adresse puis dit quoi faire ensuite.
 */
export function EmailConfirmView() {
  const { formatMessage } = useI18n();
  const confirmation = useEmailConfirm();

  return (
    <main className="flex min-h-dvh flex-col items-center justify-center gap-4 p-6 text-center">
      <meta name="referrer" content="no-referrer" />

      {confirmation.step === "checking" && (
        <p
          role="status"
          className="flex items-center gap-2 text-muted-foreground"
        >
          <Spinner aria-hidden="true" />
          {formatMessage({ id: "auth.emailConfirm.checking" })}
        </p>
      )}

      {confirmation.step === "confirmed" && (
        <>
          <MailCheckIcon aria-hidden="true" className="size-12 text-primary" />
          <h1 className="text-xl">
            {formatMessage({ id: "auth.emailConfirm.successTitle" })}
          </h1>
          <p className="text-sm text-muted-foreground">
            {formatMessage({ id: "auth.emailConfirm.successBody" })}
          </p>
        </>
      )}

      {confirmation.step === "failed" && (
        <>
          <CircleAlertIcon
            aria-hidden="true"
            className="size-12 text-destructive"
          />
          <h1 className="text-xl">
            {formatMessage({ id: "auth.emailConfirm.failedTitle" })}
          </h1>
          <p role="alert" className="max-w-sm text-sm text-muted-foreground">
            {confirmation.error
              ? authErrorMessage(confirmation.error, formatMessage)
              : formatMessage({ id: "auth.emailConfirm.missingToken" })}
          </p>
          {confirmation.canRetry && (
            <Button variant="outline" size="lg" onClick={confirmation.retry}>
              <RotateCwIcon aria-hidden="true" />
              {formatMessage({ id: "auth.emailConfirm.retry" })}
            </Button>
          )}
        </>
      )}

      {confirmation.step !== "checking" && (
        <Link
          to={CANDIDATE_ROUTES.base}
          className={buttonVariants({ size: "lg", className: "mt-2" })}
        >
          <MailIcon aria-hidden="true" />
          {formatMessage({ id: "auth.emailConfirm.open" })}
        </Link>
      )}
    </main>
  );
}
