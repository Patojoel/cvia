import type { MyCredits } from "./MyCredits";

/** Avec quoi l'action se paie : crédits offerts, un mélange, ou crédits achetés. */
export type PriceKind = "offered" | "mixed" | "bought";

export interface Price {
  cost: number;
  /** La part payée par les crédits offerts. */
  offered: number;
  kind: PriceKind;
}

/**
 * UC-021 R13 : ce que coûte une action et ce qui en est offert. Le serveur
 * dépense les crédits offerts en premier (UC-024) ; un solde trop court ou pas
 * encore lu ne promet rien.
 */
export const priceOf = (
  cost: number,
  credits: Pick<MyCredits, "balance" | "offered"> | undefined,
): Price => {
  const offered =
    credits && credits.balance >= cost ? Math.min(credits.offered, cost) : 0;
  return {
    cost,
    offered,
    kind: offered === 0 ? "bought" : offered === cost ? "offered" : "mixed",
  };
};
