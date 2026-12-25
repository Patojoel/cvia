export interface SetPaymentMethodOpenCommand {
  countryCode: string;
  method: string;
  isOpen: boolean;
  /** UC-080 R3 : l'admin accepte de fermer la recharge du pays. */
  confirmCloseTopUp: boolean;
  version: number;
}
