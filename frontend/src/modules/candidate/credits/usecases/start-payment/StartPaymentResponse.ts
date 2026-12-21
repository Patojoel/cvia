/** Le paiement lancé : son id (généré par l'API), le prix et les crédits figés. */
export interface StartPaymentResponse {
  paymentId: string;
  credits: number;
  amountMinor: number;
  currency: string;
}
