import type { PaymentMethodCode } from "../../models/Payment";

/**
 * UC-023 : payer un pack. L'API relit le prix en base ; les crédits et le prix
 * envoyés disent ce que l'écran montrait, pour refuser un pack qui a changé
 * entre-temps (UC-078 R4).
 */
export interface StartPaymentCommand {
  /**
   * En-tête `Idempotency-Key` : générée à l'ouverture de l'écran et gardée
   * pour les renvois, un renvoi après coupure rend le même paiement (R7).
   */
  idempotencyKey: string;
  packId: string;
  credits: number;
  priceMinor: number;
  method: Exclude<PaymentMethodCode, "other">;
  /** Numéro qui paie, chiffres seuls, sans l'indicatif. */
  payerNationalNumber: string;
}
