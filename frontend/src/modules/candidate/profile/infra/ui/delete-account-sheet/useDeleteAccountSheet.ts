import { useState, type FormEvent } from "react";
import { useNavigate } from "react-router-dom";

import { persistor } from "@/app/store/create-store";
import { useAppDispatch } from "@/app/store/hooks";
import { useListCountriesQuery } from "@/modules/auth/infra/api/authApi";
import { goToGoogle } from "@/modules/auth/infra/ui/googleIntent";
import { OTP_LENGTH } from "@/modules/auth/models/OtpChannel";
import type { SessionUser } from "@/modules/auth/models/SessionUser";
import {
  deletionCodeChannel,
  deletionConfirmation,
} from "@/modules/auth/models/SessionUser";
import { AUTH_ROUTES } from "@/modules/auth/routes/authRoutes";
import { deleteAccountAsync } from "@/modules/auth/usecases/delete-account/DeleteAccountAsync";
import { requestAccountDeletionCodeAsync } from "@/modules/auth/usecases/request-account-deletion-code/RequestAccountDeletionCodeAsync";
import { canRetryNow } from "@/modules/auth/models/retrySend";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { useCountdown } from "@/shared/hooks/useCountdown";

/**
 * UC-010, action destructive : un compte avec numéro reçoit un code (UC-111 : sur
 * le canal de son pays) puis confirme ; un compte sans numéro repasse par Google. Après la
 * suppression, ce téléphone oublie le compte et revient à la connexion.
 */
export function useDeleteAccountSheet(me: SessionUser | undefined) {
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const mode = deletionConfirmation(me);
  const { data: countries } = useListCountriesQuery();
  const channel = deletionCodeChannel(me, countries);
  const [codeSent, setCodeSent] = useState(false);
  const [code, setCode] = useState("");
  const [pending, setPending] = useState(false);
  const [failed, setFailed] = useState<{
    action: "send" | "confirm";
    error: ErrorState;
  } | null>(null);
  const { remaining, restart } = useCountdown(0);

  const sendCode = async () => {
    setPending(true);
    setFailed(null);
    const result = await dispatch(requestAccountDeletionCodeAsync({ channel }));
    setPending(false);
    if (requestAccountDeletionCodeAsync.fulfilled.match(result)) {
      setCodeSent(true);
      setCode("");
      restart(result.payload.resendAfterSeconds);
      return;
    }

    const refusal = result.payload ?? { kind: "unknown" };
    setFailed({ action: "send", error: refusal });
    if (refusal.retryAfterSeconds) restart(refusal.retryAfterSeconds);
  };

  const confirm = async () => {
    if (pending || code.length !== OTP_LENGTH) return;
    setPending(true);
    setFailed(null);
    const result = await dispatch(deleteAccountAsync({ code }));
    if (deleteAccountAsync.fulfilled.match(result)) {
      await persistor.purge();
      navigate(`${AUTH_ROUTES.base}?error=ACCOUNT_DELETED`, { replace: true });
      return;
    }

    setPending(false);
    const refusal = result.payload ?? { kind: "unknown" as const };
    setFailed({ action: "confirm", error: refusal });
    if (!canRetryNow(refusal)) setCode("");
  };

  return {
    mode,
    channel,
    phone: me?.phoneNumber ?? "",
    codeSent,
    code,
    setCode,
    codeLength: OTP_LENGTH,
    complete: code.length === OTP_LENGTH,
    pending,
    error: failed?.error ?? null,
    // La feuille de confirmation est ouverte tant que ce bouton se voit.
    retry:
      failed?.action === "confirm" &&
      canRetryNow(failed.error) &&
      code.length === OTP_LENGTH
        ? () => void confirm()
        : undefined,
    resendIn: remaining,
    canSend: remaining <= 0,
    sendCode: () => void sendCode(),
    confirmWithGoogle: () => goToGoogle("delete"),
    submit: (event: FormEvent) => {
      event.preventDefault();
      void confirm();
    },
  };
}

export type DeleteAccountSheetBehavior = ReturnType<
  typeof useDeleteAccountSheet
>;
