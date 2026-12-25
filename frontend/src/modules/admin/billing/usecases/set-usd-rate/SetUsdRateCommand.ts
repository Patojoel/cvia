export interface SetUsdRateCommand {
  currency: string;
  minorPerUsd: number;
  /** 0 tant qu'aucun taux n'est réglé. */
  version: number;
}
