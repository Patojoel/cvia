import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useNow } from "@/shared/hooks/useNow";

import { secondsLeftToApprove, type Payment } from "../../../models/Payment";

/** UC-023 R11 : le temps qui reste pour valider sur le téléphone, « 9:41 ». */
export function TimeLeft({ payment }: { payment: Payment }) {
  const { formatMessage } = useI18n();
  const left = secondsLeftToApprove(payment, useNow());

  return (
    <p className="flex flex-col text-[0.8125rem] text-muted-foreground">
      {formatMessage({ id: "pages.credits.payment.timeLeft" })}
      <span
        role="timer"
        className="text-[1.75rem] leading-tight font-semibold text-foreground tabular-nums"
      >
        {Math.floor(left / 60)}:{String(left % 60).padStart(2, "0")}
      </span>
    </p>
  );
}
