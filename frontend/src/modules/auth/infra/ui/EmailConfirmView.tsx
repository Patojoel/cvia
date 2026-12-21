import { CircleAlertIcon, MailCheckIcon } from "lucide-react";
import { useCallback, useEffect, useRef, useState } from "react";
import { Link } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { Button, buttonVariants } from "@/components/ui/button";
import { Spinner } from "@/components/ui/spinner";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CANDIDATE_ROUTES } from "@/modules/candidate/routes/candidateRoutes";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { confirmEmailAsync } from "../../usecases/confirm-email/ConfirmEmailAsync";
import { authErrorMessage } from "./authErrorMessage";

type Status =
  | { step: "checking" }
  | { step: "confirmed" }
  | { step: "failed"; error: ErrorState | null };

const readTokenFromUrl = (): string | null =>
  new URL(window.location.href).searchParams.get("token");

/** Retire le jeton de l'adresse : ni historique, ni référent ne le gardent. */
function removeTokenFromUrl(): void {
  const url = new URL(window.location.href);
  if (!url.searchParams.has("token")) return;
  url.searchParams.delete("token");
  window.history.replaceState(window.history.state, "", url);
}

/**
 * UC-009 : page ouverte depuis le lien reçu par e-mail, avec ou sans session
 * sur cet appareil (C1). Elle confirme l'adresse puis dit quoi faire ensuite.
 */
export function EmailConfirmView() {
  const { formatMessage } = useI18n();
  const dispatch = useAppDispatch();
  const [token] = useState(readTokenFromUrl);
  const [status, setStatus] = useState<Status>(
    token ? { step: "checking" } : { step: "failed", error: null },
  );
  // StrictMode joue l'effet deux fois : le lien est à usage unique (C2).
  const sent = useRef(false);

  const confirm = useCallback(async () => {
    if (!token) return;
    setStatus({ step: "checking" });
    const result = await dispatch(confirmEmailAsync({ token }));
    setStatus(
      confirmEmailAsync.fulfilled.match(result)
        ? { step: "confirmed" }
        : { step: "failed", error: result.payload ?? { kind: "unknown" } },
    );
  }, [dispatch, token]);

  useEffect(() => {
    removeTokenFromUrl();
    if (sent.current) return;
    sent.current = true;
    void confirm();
  }, [confirm]);

  // Réseau ou service en panne : le lien n'a pas été consommé, on peut réessayer.
  const canRetry =
    status.step === "failed" &&
    !!status.error &&
    ["network", "server", "rateLimited"].includes(status.error.kind);

  return (
    <main className="flex min-h-dvh flex-col items-center justify-center gap-4 p-6 text-center">
      <meta name="referrer" content="no-referrer" />

      {status.step === "checking" && (
        <p role="status" className="flex items-center gap-2 text-muted-foreground">
          <Spinner aria-hidden="true" />
          {formatMessage({ id: "auth.emailConfirm.checking" })}
        </p>
      )}

      {status.step === "confirmed" && (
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

      {status.step === "failed" && (
        <>
          <CircleAlertIcon
            aria-hidden="true"
            className="size-12 text-destructive"
          />
          <h1 className="text-xl">
            {formatMessage({ id: "auth.emailConfirm.failedTitle" })}
          </h1>
          <p role="alert" className="max-w-sm text-sm text-muted-foreground">
            {status.error
              ? authErrorMessage(status.error, formatMessage)
              : formatMessage({ id: "auth.emailConfirm.missingToken" })}
          </p>
          {canRetry && (
            <Button variant="outline" size="lg" onClick={() => void confirm()}>
              {formatMessage({ id: "auth.emailConfirm.retry" })}
            </Button>
          )}
        </>
      )}

      {status.step !== "checking" && (
        <Link
          to={CANDIDATE_ROUTES.base}
          className={buttonVariants({ size: "lg", className: "mt-2" })}
        >
          {formatMessage({ id: "auth.emailConfirm.open" })}
        </Link>
      )}
    </main>
  );
}
