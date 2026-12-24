import { offeredReminder } from "../../../models/MyCredits";
import { useGetMyCreditsQuery } from "../../api/creditsApi";

/**
 * Crédits (PRD E17, UC-021) : le solde et l'historique, relus à chaque
 * arrivée sur l'onglet. Une erreur n'affiche jamais une ancienne donnée.
 */
export function useCreditsPage() {
  const query = useGetMyCreditsQuery(undefined, {
    refetchOnMountOrArgChange: true,
  });
  const credits = query.isError ? undefined : query.data;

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
  };
}

export type CreditsPageBehavior = ReturnType<typeof useCreditsPage>;
