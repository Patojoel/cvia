import { useState, type FormEvent } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import {
  EMAIL_MAX_LENGTH,
  isValidEmail,
  normalizeEmail,
} from "@/modules/auth/models/email";
import { requestEmailConfirmationAsync } from "@/modules/auth/usecases/request-email-confirmation/RequestEmailConfirmationAsync";
import { canRetryNow } from "@/modules/auth/models/retrySend";
import type { ErrorState } from "@/shared/errors/getErrorState";

/**
 * UC-008 : enregistre l'adresse et lui envoie un lien ; l'erreur de forme
 * s'affiche après un premier essai. La feuille reste ouverte après l'envoi.
 */
export function useEmailSheet(pendingEmail: string | null) {
  const dispatch = useAppDispatch();
  const [email, setEmail] = useState(pendingEmail ?? "");
  const [triedOnce, setTriedOnce] = useState(false);
  const [pending, setPending] = useState(false);
  const [sentTo, setSentTo] = useState<string | null>(null);
  const [error, setError] = useState<ErrorState | null>(null);

  const send = async () => {
    setTriedOnce(true);
    setError(null);
    setSentTo(null);
    if (!isValidEmail(email)) return;

    setPending(true);
    const result = await dispatch(requestEmailConfirmationAsync({ email }));
    setPending(false);
    if (requestEmailConfirmationAsync.fulfilled.match(result)) {
      setSentTo(normalizeEmail(email));
    } else {
      setError(result.payload ?? { kind: "unknown" });
    }
  };

  return {
    email,
    setEmail,
    maxLength: EMAIL_MAX_LENGTH,
    invalid: triedOnce && !isValidEmail(email),
    pending,
    sentTo,
    error,
    retry:
      canRetryNow(error) && isValidEmail(email) ? () => void send() : undefined,
    submit: (event: FormEvent) => {
      event.preventDefault();
      void send();
    },
  };
}

export type EmailSheetBehavior = ReturnType<typeof useEmailSheet>;
