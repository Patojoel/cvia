import { useState, type FormEvent, type RefObject } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import { OTP_LENGTH } from "@/modules/auth/models/OtpChannel";
import { toE164 } from "@/modules/auth/models/phoneNumber";
import { addPhoneNumberAsync } from "@/modules/auth/usecases/add-phone-number/AddPhoneNumberAsync";
import { requestPhoneNumberCodeAsync } from "@/modules/auth/usecases/request-phone-number-code/RequestPhoneNumberCodeAsync";
import { canRetryNow } from "@/modules/auth/models/retrySend";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { useCountdown } from "@/shared/hooks/useCountdown";

import type { SentCode } from "./useNumberStep";

/**
 * UC-012, 2e étape : le code saisi ajoute le numéro au compte (R4) ; renvoi
 * après le délai donné par l'API. Après un refus, le pouce reprend à la
 * première case (`slotsRef`).
 */
export function useCodeStep(
  sent: SentCode,
  onAdded: () => void,
  slotsRef: RefObject<HTMLDivElement | null>,
) {
  const dispatch = useAppDispatch();
  const [code, setCode] = useState("");
  const [pending, setPending] = useState(false);
  const [isResending, setIsResending] = useState(false);
  const [failed, setFailed] = useState<{
    action: "verify" | "resend";
    error: ErrorState;
  } | null>(null);
  const error = failed?.error ?? null;
  const [resent, setResent] = useState(false);
  const { remaining, restart } = useCountdown(sent.resendAfterSeconds);

  const focusFirstSlot = () =>
    requestAnimationFrame(() =>
      slotsRef.current?.querySelector("input")?.focus(),
    );

  const verify = async (value: string) => {
    if (pending || value.length !== OTP_LENGTH) return;
    setPending(true);
    setFailed(null);
    setResent(false);
    const result = await dispatch(
      addPhoneNumberAsync({
        phoneNumber: toE164(sent.country, sent.nationalNumber),
        code: value,
      }),
    );
    setPending(false);
    if (addPhoneNumberAsync.fulfilled.match(result)) {
      onAdded();
      return;
    }

    const refusal = result.payload ?? { kind: "unknown" as const };
    setFailed({ action: "verify", error: refusal });
    // Après une panne le code reste, pour le revérifier sans le retaper.
    if (canRetryNow(refusal)) return;
    setCode("");
    focusFirstSlot();
  };

  const resend = async () => {
    if (isResending) return;
    setIsResending(true);
    setFailed(null);
    setResent(false);
    const result = await dispatch(
      requestPhoneNumberCodeAsync({
        countryCode: sent.country.code,
        nationalNumber: sent.nationalNumber,
        channel: sent.channel,
      }),
    );
    setIsResending(false);
    if (requestPhoneNumberCodeAsync.fulfilled.match(result)) {
      setResent(true);
      setCode("");
      restart(result.payload.resendAfterSeconds);
      focusFirstSlot();
    } else {
      const refusal = result.payload ?? { kind: "unknown" };
      setFailed({ action: "resend", error: refusal });
      if (refusal.retryAfterSeconds) restart(refusal.retryAfterSeconds);
    }
  };

  return {
    length: OTP_LENGTH,
    phone: `${sent.country.dialCode}\u00a0${sent.nationalNumber}`,
    channel: sent.channel,
    code,
    setCode,
    complete: code.length === OTP_LENGTH,
    pending,
    isResending,
    error,
    // Un renvoi raté se refait par « Renvoyer le code », après son délai.
    retry:
      failed?.action === "verify" &&
      canRetryNow(failed.error) &&
      code.length === OTP_LENGTH
        ? () => void verify(code)
        : undefined,
    /** « Code renvoyé » ne s'affiche qu'en l'absence d'erreur. */
    resent: resent && !error,
    resendIn: remaining,
    canResend: remaining <= 0,
    verify: (value: string) => void verify(value),
    resend: () => void resend(),
    submit: (event: FormEvent) => {
      event.preventDefault();
      void verify(code);
    },
  };
}

export type CodeStepBehavior = ReturnType<typeof useCodeStep>;
