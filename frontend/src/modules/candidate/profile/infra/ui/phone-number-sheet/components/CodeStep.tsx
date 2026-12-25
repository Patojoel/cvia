import { RefreshCwIcon } from "lucide-react";
import { useRef } from "react";

import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { InputOTP, InputOTPSlot } from "@/components/ui/input-otp";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { authErrorMessage } from "@/modules/auth/infra/ui/authErrorMessage";

import { useCodeStep } from "./useCodeStep";
import type { SentCode } from "./useNumberStep";

interface CodeStepProps {
  sent: SentCode;
  onChangeNumber: () => void;
  onAdded: () => void;
}

/** UC-012, 2e étape : saisie du code reçu. */
export function CodeStep({ sent, onChangeNumber, onAdded }: CodeStepProps) {
  const { formatMessage } = useI18n();
  const slotsRef = useRef<HTMLDivElement>(null);
  const step = useCodeStep(sent, onAdded, slotsRef);

  const channel = formatMessage({
    id:
      step.channel === "whatsapp"
        ? "auth.phone.channelWhatsapp"
        : "auth.phone.channelSms",
  });

  return (
    <form noValidate onSubmit={step.submit} className="flex flex-col gap-5">
      <div className="flex flex-col items-start gap-1">
        <p className="text-sm leading-relaxed text-muted-foreground">
          {formatMessage({
            id: "auth.otp.subtitle",
            values: {
              channel,
              phone: step.phone,
            },
          })}
        </p>
        <button
          type="button"
          onClick={onChangeNumber}
          className="-mx-1 inline-flex min-h-11 items-center px-1 text-sm font-medium text-primary underline-offset-4 outline-none hover:underline focus-visible:ring-2 focus-visible:ring-ring"
        >
          {formatMessage({ id: "auth.otp.changeNumber" })}
        </button>
      </div>

      {step.error && (
        <Alert variant="destructive">
          <AlertDescription>
            {authErrorMessage(step.error, formatMessage)}
          </AlertDescription>
        </Alert>
      )}
      {step.resent && (
        <p role="status" className="text-sm text-muted-foreground">
          {formatMessage({ id: "auth.otp.resent" })}
        </p>
      )}

      <div ref={slotsRef}>
        <InputOTP
          length={step.length}
          value={step.code}
          onValueChange={step.setCode}
          onValueComplete={step.verify}
          aria-label={formatMessage({ id: "auth.otp.title" })}
        >
          {Array.from({ length: step.length }, (_, i) => (
            <InputOTPSlot
              key={i}
              autoFocus={i === 0}
              aria-invalid={!!step.error}
              aria-label={formatMessage({
                id: "auth.otp.digit",
                values: { index: i + 1 },
              })}
            />
          ))}
        </InputOTP>
      </div>

      <div className="flex flex-col items-center gap-1 text-sm">
        {!step.canResend ? (
          <span
            className="flex min-h-11 items-center text-muted-foreground tabular-nums"
            aria-live="polite"
          >
            {formatMessage({
              id: "auth.otp.resendIn",
              values: { seconds: step.resendIn },
            })}
          </span>
        ) : (
          <Button
            type="button"
            variant="ghost"
            onClick={step.resend}
            disabled={step.pending}
            pendingLabel={
              step.isResending && formatMessage({ id: "loading.code" })
            }
          >
            <RefreshCwIcon aria-hidden="true" />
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
        disabled={!step.complete}
        pendingLabel={
          step.pending && formatMessage({ id: "auth.otp.verifying" })
        }
      >
        {formatMessage({ id: "auth.otp.submit" })}
      </Button>
    </form>
  );
}
