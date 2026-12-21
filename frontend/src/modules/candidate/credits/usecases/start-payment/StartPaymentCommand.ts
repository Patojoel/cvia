import type { PaymentMethodCode } from "../../models/Payment";

/** UC-023 : payer un pack. Le prix n'est jamais envoyé : l'API le relit en base. */
export interface StartPaymentCommand {
  /**
   * En-tête `Idempotency-Key` : générée à l'ouverture de l'écran et gardée
   * pour les renvois, un renvoi après coupure rend le même paiement (R7).
   */
  idempotencyKey: string;
  packId: string;
  method: Exclude<PaymentMethodCode, "other">;
  /** Numéro qui paie, chiffres seuls, sans l'indicatif. */
  payerNationalNumber: string;
}
