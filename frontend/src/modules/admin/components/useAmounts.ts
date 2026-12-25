import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { toMajorUnits, usdFractionDigits } from "../billing/models/money";

const MICROS_PER_USD = 1_000_000;

/** Écrire un coût IA (micro-dollars), un montant de paiement et une part. */
export function useAmounts() {
  const { formatNumber } = useI18n();

  return {
    usd: (micros: number) => {
      const amount = micros / MICROS_PER_USD;
      const digits = usdFractionDigits(amount);
      return formatNumber(amount, {
        style: "currency",
        currency: "USD",
        currencyDisplay: "code",
        minimumFractionDigits: digits,
        maximumFractionDigits: digits,
      });
    },
    money: (minor: number, currency: string) =>
      formatNumber(toMajorUnits(minor, currency), {
        style: "currency",
        currency,
      }),
    percent: (share: number) =>
      formatNumber(share, { style: "percent", maximumFractionDigits: 1 }),
  };
}
