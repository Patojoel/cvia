import { useGetMeQuery } from "@/modules/auth/infra/api/authApi";

import { useGetMyCreditsQuery } from "../../../../../credits/infra/api/creditsApi";
import { useCreditsRecheck } from "../../../../../credits/infra/ui/waiting-credits/useCreditsRecheck";

/**
 * Accueil (PRD E04, UC-021 R10) : le solde. Si le numéro vient d'être
 * vérifié et que les crédits de bienvenue ne sont pas encore arrivés, le
 * solde se relit une fois, un peu plus tard (R7).
 */
export function useHomeCredits() {
  const { data: me } = useGetMeQuery();
  const creditsQuery = useGetMyCreditsQuery(undefined, {
    refetchOnMountOrArgChange: true,
  });
  const credits = creditsQuery.isError ? undefined : creditsQuery.data;
  useCreditsRecheck(credits, me?.phoneNumber, creditsQuery.refetch);

  return {
    userId: me?.id,
    credits,
    balance: credits?.balance,
    /** Le solde n'a pas pu être lu : l'onglet Crédits dit pourquoi et propose de réessayer. */
    isUnavailable: creditsQuery.isError,
  };
}

export type HomeCreditsBehavior = ReturnType<typeof useHomeCredits>;
