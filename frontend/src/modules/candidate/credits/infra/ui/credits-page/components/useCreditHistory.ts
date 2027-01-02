import { usePaging } from "@/shared/hooks/usePaging";

import { useListMyCreditEntriesQuery } from "../../../api/creditsApi";

/** UC-021 R9 : tout l'historique, page par page ; l'ancienne page reste visible pendant la lecture. */
export function useCreditHistory() {
  const paging = usePaging();
  const query = useListMyCreditEntriesQuery(
    { page: paging.page, size: paging.size },
    { refetchOnMountOrArgChange: true },
  );
  const read = query.isError ? undefined : query.data;

  return {
    entries: read?.entries ?? [],
    pagination: read && paging.paginationOf(read),
    isInitialLoading: query.isLoading,
    isRefetching: query.isFetching && read !== undefined,
    isError: query.isError,
    error: query.error,
    isRetrying: query.isFetching,
    retry: () => void query.refetch(),
  };
}

export type CreditHistoryBehavior = ReturnType<typeof useCreditHistory>;
