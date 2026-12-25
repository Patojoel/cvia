export interface SetCreditPackSaleCommand {
  countryCode: string;
  packId: string;
  onSale: boolean;
  /** UC-079 R3 : l'admin accepte de fermer la recharge du pays. */
  confirmCloseTopUp: boolean;
  version: number;
}
