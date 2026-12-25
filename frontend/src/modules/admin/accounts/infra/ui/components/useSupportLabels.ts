import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { toMajorUnits } from "../../../../billing/models/money";
import {
  isAiJobKind,
  type SupportAiJob,
  type SupportPayment,
} from "../../../models/SupportAccount";

/** Comment nommer un paiement ou une tâche : la fiche et la correction. */
export function useSupportLabels() {
  const { formatMessage, formatDate, formatNumber } = useI18n();
  const when = (value: string) =>
    formatDate(value, { dateStyle: "short", timeStyle: "short" });

  return {
    when,
    job: (job: SupportAiJob) =>
      isAiJobKind(job.kind)
        ? formatMessage({ id: `admin.job.${job.kind}` })
        : job.kind,
    payment: (payment: SupportPayment) =>
      `${payment.packName} · ${formatNumber(
        toMajorUnits(payment.amountMinor, payment.currency),
        { style: "currency", currency: payment.currency },
      )}`,
  };
}
