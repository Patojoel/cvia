import type { Paging } from "@/shared/utils/pagination";

/** Routes de l'API des crédits (relatives à `VITE_API_BASE_URL`). */
export const creditsApiRoutes = {
  myCredits: "me/credits",
  myCreditEntries: ({ page, size }: Paging) =>
    `me/credits/entries?page=${page}&size=${size}`,
  myCreditPacks: "me/credit-packs",
  myPaymentMethods: "me/payment-methods",
  myPayments: "me/payments",
  myPayment: (paymentId: string) =>
    `me/payments/${encodeURIComponent(paymentId)}`,
} as const;
