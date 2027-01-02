import type { PillTone } from "@/components/ui/pill";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useListPages } from "@/shared/hooks/usePaging";

import {
  paymentMethodName,
  type AiJobStatus,
  type PaymentStatus,
  type SupportAccount,
} from "../../../../models/SupportAccount";
import { useSupportLabels } from "../../components/useSupportLabels";

const PAYMENT_TONES: Record<PaymentStatus, PillTone> = {
  pending: "warning",
  expired: "neutral",
  confirmed: "success",
  failed: "danger",
  other: "neutral",
};

const JOB_TONES: Record<AiJobStatus, PillTone> = {
  pending: "warning",
  succeeded: "success",
  failed: "danger",
  other: "neutral",
};

/** UC-075 : les trois historiques du compte ; chacun garde sa page. */
export function useAccountHistory(sheet: SupportAccount) {
  const { formatMessage, formatDate, formatNumber } = useI18n();
  const labels = useSupportLabels();
  const { when } = labels;
  const aiJobs = useListPages(sheet.aiJobs, { name: "aiJobs" });
  const movements = useListPages(sheet.movements, { name: "movements" });
  const payments = useListPages(sheet.payments, { name: "payments" });
  const signed = (amount: number) =>
    formatNumber(amount, { signDisplay: "exceptZero" });

  return [
    {
      key: "aiJobs",
      title: "admin.sheet.aiJobs",
      pagination: aiJobs.pagination,
      rows: aiJobs.items.map((job) => ({
        title: labels.job(job),
        detail: [
          when(job.requestedAt),
          job.reservedCredits === null
            ? formatMessage({ id: "admin.sheet.free" })
            : formatMessage({
                id: `admin.sheet.reservation.${job.reservationOutcome ?? "open"}`,
                values: { count: job.reservedCredits },
              }),
          job.errorCode,
        ],
        pill: {
          tone: JOB_TONES[job.status],
          text: formatMessage({ id: `admin.sheet.job.${job.status}` }),
        },
      })),
    },
    {
      key: "movements",
      title: "admin.sheet.movements",
      pagination: movements.pagination,
      rows: movements.items.map((movement) => ({
        title: formatMessage({ id: `admin.sheet.kind.${movement.kind}` }),
        detail: [
          when(movement.createdAt),
          movement.adjustmentReason &&
            formatMessage({
              id: `admin.correction.reason.${movement.adjustmentReason}`,
            }),
          movement.expiresAt &&
            formatMessage({
              id: "admin.sheet.expires",
              values: { date: formatDate(movement.expiresAt) },
            }),
        ],
        pill: {
          tone: (movement.amount > 0 ? "success" : "neutral") as PillTone,
          text: signed(movement.amount),
        },
      })),
    },
    {
      key: "payments",
      title: "admin.sheet.payments",
      pagination: payments.pagination,
      rows: payments.items.map((payment) => ({
        title: labels.payment(payment),
        detail: [
          when(payment.requestedAt),
          formatMessage({
            id: "admin.credits",
            values: { count: payment.credits },
          }),
          paymentMethodName(payment.method),
          payment.providerRef,
        ],
        pill: {
          tone: PAYMENT_TONES[payment.status],
          text: formatMessage({ id: `admin.sheet.payment.${payment.status}` }),
        },
      })),
    },
  ] as const;
}

export type AccountHistoryBehavior = ReturnType<typeof useAccountHistory>;
