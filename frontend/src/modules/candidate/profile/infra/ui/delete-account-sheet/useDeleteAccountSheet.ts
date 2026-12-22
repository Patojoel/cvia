import { useState, type FormEvent } from "react";
import { useNavigate } from "react-router-dom";

import { persistor } from "@/app/store/create-store";
import { useAppDispatch } from "@/app/store/hooks";
import { goToGoogle } from "@/modules/auth/infra/ui/googleIntent";
import { OTP_LENGTH } from "@/modules/auth/models/OtpChannel";
import type { SessionUser } from "@/modules/auth/models/SessionUser";
import { deletionConfirmation } from "@/modules/auth/models/SessionUser";
import { AUTH_ROUTES } from "@/modules/auth/routes/authRoutes";
import { deleteAccountAsync } from "@/modules/auth/usecases/delete-account/DeleteAccountAsync";
import { requestAccountDeletionCodeAsync } from "@/modules/auth/usecases/request-account-deletion-code/RequestAccountDeletionCodeAsync";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { useCountdown } from "@/shared/hooks/useCountdown";

/**
 * UC-010, action destructive : un compte avec numéro reçoit un code par SMS
 * puis confirme ; un compte sans numéro repasse par Google. Après la
 * suppression, ce téléphone oublie le compte et revient à la connexion.
 */
export function useDeleteAccountSheet(me: SessionUser | undefined) {
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const mode = deletionConfirmation(me);
  const [codeSent, setCodeSent] = useState(false);
  const [code, setCode] = useState("");
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);
  const { remaining, restart } = useCountdown(0);

  const sendCode = async () => {
    setPending(true);
    setError(null);
    const result = await dispatch(
      requestAccountDeletionCodeAsync({ channel: "sms" }),
    );
    setPending(false);
    if (requestAccountDeletionCodeAsync.fulfilled.match(result)) {
      setCodeSent(true);
      setCode("");
      restart(result.payload.resendAfterSeconds);
      return;
    }

    const refusal = result.payload ?? { kind: "unknown" };
    setError(refusal);
    if (refusal.retryAfterSeconds) restart(refusal.retryAfterSeconds);
  };

  const confirm = async () => {
    if (pending || code.length !== OTP_LENGTH) return;
    setPending(true);
    setError(null);
    const result = await dispatch(deleteAccountAsync({ code }));
    if (deleteAccountAsync.fulfilled.match(result)) {
      await persistor.purge();
      navigate(`${AUTH_ROUTES.base}?error=ACCOUNT_DELETED`, { replace: true });
      return;
    }

    setPending(false);
    setError(result.payload ?? { kind: "unknown" });
    setCode("");
  };

  return {
    mode,
    phone: me?.phoneNumber ?? "",
    codeSent,
    code,
    setCode,
    codeLength: OTP_LENGTH,
    complete: code.length === OTP_LENGTH,
    pending,
    error,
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
