/** Routes de l'API des crédits (relatives à `VITE_API_BASE_URL`). */
export const creditsApiRoutes = {
  myCredits: "me/credits",
  myCreditPacks: "me/credit-packs",
  myPaymentMethods: "me/payment-methods",
  myPayments: "me/payments",
  myPayment: (paymentId: string) =>
    `me/payments/${encodeURIComponent(paymentId)}`,
} as const;
