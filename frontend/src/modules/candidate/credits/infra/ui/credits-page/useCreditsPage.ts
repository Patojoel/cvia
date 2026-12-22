import { candidatePaths } from "../../../../routes/candidateRoutes";
import { packToSuggest } from "../../../models/CreditPack";
import { offeredReminder } from "../../../models/MyCredits";
import {
  useGetMyCreditPacksQuery,
  useGetMyCreditsQuery,
} from "../../api/creditsApi";

/**
 * Crédits (PRD E17, UC-021) : le solde et l'historique, relus à chaque
 * arrivée sur l'onglet. Une erreur n'affiche jamais une ancienne donnée.
 */
export function useCreditsPage() {
  const query = useGetMyCreditsQuery(undefined, {
    refetchOnMountOrArgChange: true,
  });
  const credits = query.isError ? undefined : query.data;
  const packsQuery = useGetMyCreditPacksQuery();
  const suggested = packsQuery.data && packToSuggest(packsQuery.data);

  return {
    credits,
    isInitialLoading: query.isLoading,
    isRefetching: query.isFetching && credits !== undefined,
    isError: query.isError,
    error: query.error,
    isEmpty: credits?.entries.length === 0,
    isRetrying: query.isFetching,
    retry: () => void query.refetch(),
    /** UC-024 : les crédits offerts restants et leur échéance, ou rien. */
    offered: credits && offeredReminder(credits, new Date()),
    /** UC-023 : le lien du bouton « Recharger » ; `null` si la recharge n'est pas ouverte. */
    topUpPath: suggested ? candidatePaths.payPack(suggested.id) : null,
  };
}

export type CreditsPageBehavior = ReturnType<typeof useCreditsPage>;
