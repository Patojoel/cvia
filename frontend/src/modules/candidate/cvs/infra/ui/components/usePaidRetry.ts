import { useGetMyCreditsQuery } from "@/modules/candidate/credits/infra/api/creditsApi";

/** Le solde face au prix d'une nouvelle demande. */
export function usePaidRetry(cost: number) {
  // 2. Lectures
  const balance = useGetMyCreditsQuery().data?.balance;

  // 7. Contrat rendu à la vue
  return {
    balance: balance ?? 0,
    canAfford: (balance ?? 0) >= cost,
    isShort: balance !== undefined && balance < cost,
  };
}

export type PaidRetryBehavior = ReturnType<typeof usePaidRetry>;
