import { candidatePaths } from "../../../../routes/candidateRoutes";
import { useGetMyGlobalCvQuery } from "../../api/cvsApi";

/**
 * Mes CV : les CV adaptés, un par offre, en cartes. Ils naîtront avec le
 * module des offres ; d'ici là, l'écran dit quoi faire ensuite. Sans CV
 * global, il faut d'abord le créer : chaque CV adapté part de lui.
 */
export function useTailoredCvsPage() {
  // 2. Lectures
  const globalCvQuery = useGetMyGlobalCvQuery();

  // 4. Valeurs dérivées
  const error = globalCvQuery.error;
  const hasNoGlobalCv = !!error && "kind" in error && error.kind === "notFound";

  // 7. Contrat rendu à la vue
  return {
    isInitialLoading: globalCvQuery.isLoading,
    isError: globalCvQuery.isError && !hasNoGlobalCv,
    error,
    isRetrying: globalCvQuery.isFetching,
    retry: () => void globalCvQuery.refetch(),
    hasGlobalCv: !!globalCvQuery.data && !hasNoGlobalCv,
    globalCvHref: candidatePaths.globalCv,
    newOfferHref: candidatePaths.newOffer,
  };
}

export type TailoredCvsPageBehavior = ReturnType<typeof useTailoredCvsPage>;
