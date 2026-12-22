import { useGetMyCvDraftQuery, useGetMyGlobalCvQuery } from "../../api/cvsApi";

/**
 * Mes CV (orchestrateur) : sans CV global, les façons de le créer (E05) ;
 * avec, le CV et son score (E08). Un brouillon commencé se propose à la reprise.
 */
export function useGlobalCvPage() {
  // 2. Lectures
  const cvQuery = useGetMyGlobalCvQuery();
  const draftQuery = useGetMyCvDraftQuery();

  // 4. Valeurs dérivées
  const error = cvQuery.error;
  const hasNoCv = !!error && "kind" in error && error.kind === "notFound";

  // 7. Contrat rendu à la vue
  return {
    isInitialLoading: cvQuery.isLoading,
    isError: cvQuery.isError && !hasNoCv,
    error,
    isRetrying: cvQuery.isFetching,
    retry: () => void cvQuery.refetch(),
    hasNoCv,
    globalCv: hasNoCv ? undefined : cvQuery.data,
    hasDraft: !!draftQuery.data?.updatedAt,
  };
}

export type GlobalCvPageBehavior = ReturnType<typeof useGlobalCvPage>;
