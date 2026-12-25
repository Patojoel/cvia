import { RefreshCwIcon } from "lucide-react";
import { useRef } from "react";

import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { InputOTP, InputOTPSlot } from "@/components/ui/input-otp";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { authErrorMessage } from "../../authErrorMessage";
import type { AuthFlowBehavior } from "../useAuthFlow";
import { useOtpForm } from "./useOtpForm";

/**
 * E03 : six cases (Base UI OTPField : collage, remplissage du SMS), envoi au
 * sixième chiffre, renvoi après le délai donné par l'API.
 */
export function OtpForm({
  flow,
  className,
}: {
  flow: AuthFlowBehavior;
  className?: string;
}) {
  const { formatMessage } = useI18n();
  const slotsRef = useRef<HTMLDivElement>(null);
  const form = useOtpForm(flow, slotsRef);

  if (!form.phone) return null;

  const channel = formatMessage({
    id:
      form.channel === "whatsapp"
        ? "auth.phone.channelWhatsapp"
        : "auth.phone.channelSms",
  });

  return (
    <form
      noValidate
      onSubmit={form.submit}
      className={cn("flex flex-col gap-5", className)}
    >
      <div className="flex flex-col items-start gap-1">
        <p className="text-sm leading-relaxed text-muted-foreground">
          {formatMessage({
            id: "auth.otp.subtitle",
            values: {
              channel,
              phone: form.phone,
            },
          })}
        </p>
        <button
          type="button"
          onClick={form.changeNumber}
          className="-mx-1 inline-flex min-h-11 items-center px-1 text-sm font-medium text-primary underline-offset-4 outline-none hover:underline focus-visible:ring-2 focus-visible:ring-ring"
        >
          {formatMessage({ id: "auth.otp.changeNumber" })}
        </button>
      </div>

      {form.error && (
        <Alert variant="destructive">
          <AlertDescription>
            {authErrorMessage(form.error, formatMessage)}
          </AlertDescription>
        </Alert>
      )}
      {form.resent && (
        <p role="status" className="text-sm text-muted-foreground">
          {formatMessage({ id: "auth.otp.resent" })}
        </p>
      )}

      <div ref={slotsRef}>
        <InputOTP
          length={form.length}
          value={form.code}
          onValueChange={form.setCode}
          onValueComplete={form.verify}
          aria-label={formatMessage({ id: "auth.otp.title" })}
        >
          {Array.from({ length: form.length }, (_, i) => (
            <InputOTPSlot
              key={i}
              autoFocus={i === 0}
              aria-invalid={!!form.error}
              aria-label={formatMessage({
                id: "auth.otp.digit",
                values: { index: i + 1 },
              })}
            />
          ))}
        </InputOTP>
      </div>

      <div className="flex flex-col items-center gap-1 text-sm">
        {!form.canResend ? (
          <span
            className="flex min-h-11 items-center text-muted-foreground tabular-nums"
            aria-live="polite"
          >
            {formatMessage({
              id: "auth.otp.resendIn",
              values: { seconds: form.resendIn },
            })}
          </span>
        ) : (
          <Button
            type="button"
            variant="ghost"
            onClick={form.resend}
            disabled={form.pending}
            pendingLabel={
              form.isResending && formatMessage({ id: "loading.code" })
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
        className="w-full"
        disabled={!form.complete}
        pendingLabel={
          form.pending && formatMessage({ id: "auth.otp.verifying" })
        }
      >
        {formatMessage({ id: "auth.otp.submit" })}
      </Button>
    </form>
  );
}
