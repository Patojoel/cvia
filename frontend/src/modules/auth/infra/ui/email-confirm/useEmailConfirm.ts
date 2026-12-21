import { useCallback, useEffect, useRef, useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { canRetryEmailConfirmation } from "../../../models/email";
import { confirmEmailAsync } from "../../../usecases/confirm-email/ConfirmEmailAsync";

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
 * UC-009 : confirme l'adresse avec le jeton du lien, une seule fois (C2), puis
 * dit si l'on peut réessayer (le lien n'a pas été consommé).
 */
export function useEmailConfirm() {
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

  return {
    step: status.step,
    /** Refus de l'API ; `null` quand le lien n'avait pas de jeton. */
    error: status.step === "failed" ? status.error : null,
    canRetry:
      status.step === "failed" && canRetryEmailConfirmation(status.error),
    retry: () => void confirm(),
  };
}

export type EmailConfirmBehavior = ReturnType<typeof useEmailConfirm>;
