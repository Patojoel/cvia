import { ActionError } from "@/components/feedback/ActionError";
import { Button } from "@/components/ui/button";
import { InputOTP, InputOTPSlot } from "@/components/ui/input-otp";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { authErrorMessage } from "@/modules/auth/infra/ui/authErrorMessage";
import { OTP_CHANNEL_LABELS } from "@/modules/auth/models/OtpChannel";
import type { SessionUser } from "@/modules/auth/models/SessionUser";

import { useDeleteAccountSheet } from "./useDeleteAccountSheet";

interface DeleteAccountSheetProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  me: SessionUser | undefined;
}

/** UC-010 : supprimer son compte, sans retour, après confirmation. */
export function DeleteAccountSheet({
  open,
  onOpenChange,
  me,
}: DeleteAccountSheetProps) {
  const { formatMessage } = useI18n();
  const sheet = useDeleteAccountSheet(me);

  return (
    <Sheet open={open} onOpenChange={onOpenChange}>
      <SheetContent side="bottom" className="mx-auto max-w-2xl rounded-t-2xl">
        <SheetHeader>
          <SheetTitle>
            {formatMessage({ id: "pages.profile.deleteSheet.title" })}
          </SheetTitle>
          <SheetDescription>
            {formatMessage({ id: "pages.profile.deleteSheet.description" })}
          </SheetDescription>
        </SheetHeader>

        <form
          noValidate
          onSubmit={sheet.submit}
          className="flex flex-col gap-5 px-4 pb-6"
        >
          <ActionError
            message={
              sheet.error && authErrorMessage(sheet.error, formatMessage)
            }
            onRetry={sheet.retry}
          />

          {sheet.mode === "google" && (
            <>
              <p className="text-sm text-muted-foreground">
                {formatMessage({ id: "pages.profile.deleteSheet.googleHint" })}
              </p>
              <Button
                type="button"
                size="lg"
                variant="destructive"
                onClick={sheet.confirmWithGoogle}
              >
                {formatMessage({ id: "pages.profile.deleteSheet.withGoogle" })}
              </Button>
            </>
          )}

          {sheet.mode === "code" && sheet.codeSent && (
            <>
              <p role="status" className="text-sm text-muted-foreground">
                {formatMessage({
                  id: "pages.profile.deleteSheet.codeSent",
                  values: { phone: sheet.phone },
                })}
              </p>
              <InputOTP
                length={sheet.codeLength}
                value={sheet.code}
                onValueChange={sheet.setCode}
                aria-label={formatMessage({ id: "auth.otp.title" })}
              >
                {Array.from({ length: sheet.codeLength }, (_, i) => (
                  <InputOTPSlot
                    key={i}
                    autoFocus={i === 0}
                    aria-invalid={!!sheet.error}
                    aria-label={formatMessage({
                      id: "auth.otp.digit",
                      values: { index: i + 1 },
                    })}
                  />
                ))}
              </InputOTP>
              <Button
                type="submit"
                size="lg"
                variant="destructive"
                disabled={!sheet.complete}
                pendingLabel={
                  sheet.pending &&
                  formatMessage({ id: "pages.profile.deleteSheet.deleting" })
                }
              >
                {formatMessage({ id: "pages.profile.deleteSheet.confirm" })}
              </Button>
            </>
          )}

          {sheet.mode === "code" &&
            (sheet.canSend ? (
              <Button
                type="button"
                size="lg"
                variant={sheet.codeSent ? "ghost" : "destructive"}
                onClick={sheet.sendCode}
                disabled={sheet.pending}
                pendingLabel={
                  !sheet.codeSent &&
                  sheet.pending &&
                  formatMessage({ id: "pages.profile.deleteSheet.sending" })
                }
              >
                {formatMessage({
                  id: sheet.codeSent
                    ? "auth.otp.resend"
                    : "pages.profile.deleteSheet.sendCode",
                  values: {
                    channel: formatMessage({
                      id: OTP_CHANNEL_LABELS[sheet.channel],
                    }),
                  },
                })}
              </Button>
            ) : (
              <span
                className="flex min-h-11 items-center justify-center text-sm text-muted-foreground tabular-nums"
                aria-live="polite"
              >
                {formatMessage({
                  id: "auth.otp.resendIn",
                  values: { seconds: sheet.resendIn },
                })}
              </span>
            ))}

          <Button
            type="button"
            variant="ghost"
            onClick={() => onOpenChange(false)}
          >
            {formatMessage({ id: "pages.profile.deleteSheet.cancel" })}
          </Button>
        </form>
      </SheetContent>
    </Sheet>
  );
}
