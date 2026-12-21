import { useEffect, useRef, useState, type FormEvent } from "react";

import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { InputOTP, InputOTPSlot } from "@/components/ui/input-otp";
import { Spinner } from "@/components/ui/spinner";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { cn } from "@/shared/lib/utils";

import { authErrorMessage } from "../authErrorMessage";
import type { AuthFlow } from "./useAuthFlow";

const LENGTH = 6;

function useCountdown(seconds: number) {
  const [remaining, setRemaining] = useState(seconds);

  useEffect(() => {
    if (remaining <= 0) return;
    const timer = window.setTimeout(() => setRemaining((r) => r - 1), 1000);
    return () => window.clearTimeout(timer);
  }, [remaining]);

  return { remaining, restart: (next: number) => setRemaining(next) };
}

function formatPhone(dialCode: string, phone: string) {
  // Espaces insécables : le numéro ne se coupe jamais en fin de ligne.
  return `${dialCode} ${phone.replace(/(\d{1,2})(?=(\d{2})+$)/g, "$1 ")}`
    .trim()
    .replace(/ /g, "\u00a0");
}

/**
 * E03 : six cases (Base UI OTPField : collage, remplissage du SMS), envoi au
 * sixième chiffre, renvoi après le délai donné par l'API.
 */
export function OtpForm({
  flow,
  className,
}: {
  flow: AuthFlow;
  className?: string;
}) {
  const { formatMessage } = useI18n();
  const [code, setCode] = useState("");
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);
  const [resent, setResent] = useState(false);
  const { remaining, restart } = useCountdown(flow.resendAfterSeconds);
  const complete = code.length === LENGTH;
  const slotsRef = useRef<HTMLDivElement>(null);

  /** Après un refus, le pouce reprend à la première case, sans toucher l'écran. */
  const focusFirstSlot = () =>
    slotsRef.current?.querySelector("input")?.focus();

  const verify = async (value: string) => {
    if (pending || value.length !== LENGTH) return;
    setPending(true);
    setError(null);
    setResent(false);
    const refusal = await flow.verify(value);
    setPending(false);
    if (refusal) {
      setError(refusal);
      setCode("");
      requestAnimationFrame(focusFirstSlot);
    }
  };

  const resend = async () => {
    setError(null);
    setResent(false);
    const result = await flow.resend();
    if (result.ok) {
      setResent(true);
      setCode("");
      requestAnimationFrame(focusFirstSlot);
      restart(result.response.resendAfterSeconds);
    } else {
      setError(result.error);
      if (result.error.retryAfterSeconds)
        restart(result.error.retryAfterSeconds);
    }
  };

  const onSubmit = (event: FormEvent) => {
    event.preventDefault();
    void verify(code);
  };

  if (!flow.country) return null;

  const channel = formatMessage({
    id:
      flow.channel === "whatsapp"
        ? "auth.phone.channelWhatsapp"
        : "auth.phone.channelSms",
  });

  return (
    <form
      noValidate
      onSubmit={onSubmit}
      className={cn("flex flex-col gap-5", className)}
    >
      <div className="flex flex-col items-start gap-1">
        <p className="text-sm leading-relaxed text-muted-foreground">
          {formatMessage({
            id: "auth.otp.subtitle",
            values: {
              channel,
              phone: formatPhone(flow.country.dialCode, flow.phone),
            },
          })}
        </p>
        <button
          type="button"
          onClick={() => flow.goTo("phone")}
          className="-mx-1 inline-flex min-h-11 items-center px-1 text-sm font-medium text-primary underline-offset-4 outline-none hover:underline focus-visible:ring-2 focus-visible:ring-ring"
        >
          {formatMessage({ id: "auth.otp.changeNumber" })}
        </button>
      </div>

      {error && (
        <Alert variant="destructive">
          <AlertDescription>
            {authErrorMessage(error, formatMessage)}
          </AlertDescription>
        </Alert>
      )}
      {resent && !error && (
        <p role="status" className="text-sm text-muted-foreground">
          {formatMessage({ id: "auth.otp.resent" })}
        </p>
      )}

      <div ref={slotsRef}>
        <InputOTP
          length={LENGTH}
          value={code}
          onValueChange={setCode}
          onValueComplete={(value: string) => void verify(value)}
          aria-label={formatMessage({ id: "auth.otp.title" })}
        >
          {Array.from({ length: LENGTH }, (_, i) => (
            <InputOTPSlot
              key={i}
              autoFocus={i === 0}
              aria-invalid={!!error}
              aria-label={formatMessage({
                id: "auth.otp.digit",
                values: { index: i + 1 },
              })}
            />
          ))}
        </InputOTP>
      </div>

      <div className="flex flex-col items-center gap-1 text-sm">
        {remaining > 0 ? (
          <span
            className="flex min-h-11 items-center text-muted-foreground tabular-nums"
            aria-live="polite"
          >
            {formatMessage({
              id: "auth.otp.resendIn",
              values: { seconds: remaining },
            })}
          </span>
        ) : (
          <Button
            type="button"
            variant="ghost"
            onClick={() => void resend()}
            disabled={pending}
          >
            {formatMessage({ id: "auth.otp.resend" })}
          </Button>
        )}
        <span className="text-xs text-muted-foreground">
          {formatMessage({ id: "auth.otp.validity" })}
        </span>
      </div>

      <Button
        type="submit"
        size="lg"
        className="w-full"
        disabled={!complete || pending}
      >
        {pending && <Spinner aria-hidden="true" />}
        {formatMessage({
          id: pending ? "auth.otp.verifying" : "auth.otp.submit",
        })}
      </Button>
    </form>
  );
}
