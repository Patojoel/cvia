import { useState, type FormEvent, type RefObject } from "react";

import type { ErrorState } from "@/shared/errors/getErrorState";
import { useCountdown } from "@/shared/hooks/useCountdown";

import { OTP_LENGTH } from "../../../../models/OtpChannel";
import { canRetryNow } from "../../../../models/retrySend";
import { displayPhoneNumber } from "../../../../models/phoneNumber";
import type { AuthFlowBehavior } from "../useAuthFlow";

/**
 * E03 : envoi au sixième chiffre, renvoi après le délai donné par l'API.
 * Après un refus, le pouce reprend à la première case (`slotsRef`) sans
 * toucher l'écran.
 */
export function useOtpForm(
  flow: AuthFlowBehavior,
  slotsRef: RefObject<HTMLDivElement | null>,
) {
  const [code, setCode] = useState("");
  const [pending, setPending] = useState(false);
  const [isResending, setIsResending] = useState(false);
  const [failed, setFailed] = useState<{
    action: "verify" | "resend";
    error: ErrorState;
  } | null>(null);
  const [resent, setResent] = useState(false);
  const { remaining, restart } = useCountdown(flow.resendAfterSeconds);

  const focusFirstSlot = () =>
    requestAnimationFrame(() =>
      slotsRef.current?.querySelector("input")?.focus(),
    );

  const verify = async (value: string) => {
    if (pending || value.length !== OTP_LENGTH) return;
    setPending(true);
    setFailed(null);
    setResent(false);
    const refusal = await flow.verify(value);
    setPending(false);
    if (refusal) {
      setFailed({ action: "verify", error: refusal });
      // Après une panne le code reste, pour le revérifier sans le retaper.
      if (canRetryNow(refusal)) return;
      setCode("");
      focusFirstSlot();
    }
  };

  const resend = async () => {
    if (isResending) return;
    setIsResending(true);
    setFailed(null);
    setResent(false);
    const result = await flow.resend();
    setIsResending(false);
    if (result.ok) {
      setResent(true);
      setCode("");
      focusFirstSlot();
      restart(result.response.resendAfterSeconds);
    } else {
      setFailed({ action: "resend", error: result.error });
      if (result.error.retryAfterSeconds)
        restart(result.error.retryAfterSeconds);
    }
  };

  const error = failed?.error ?? null;

  return {
    length: OTP_LENGTH,
    phone: flow.country
      ? displayPhoneNumber(flow.country.dialCode, flow.phone)
      : null,
    channel: flow.channel,
    changeNumber: () => flow.goTo("phone"),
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

export type OtpFormBehavior = ReturnType<typeof useOtpForm>;
