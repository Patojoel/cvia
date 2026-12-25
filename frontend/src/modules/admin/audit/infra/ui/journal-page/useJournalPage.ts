import { useState } from "react";

import { useGetMeQuery } from "@/modules/auth/infra/api/authApi";

import {
  groupByDay,
  isAuditAction,
  type AuditAction,
} from "../../../models/AuditEntry";
import { useListAuditEntriesInfiniteQuery } from "../../api/auditApi";

/** UC-086 : le journal, filtré par action, page après page. */
export function useJournalPage() {
  const [action, setAction] = useState<AuditAction | null>(null);
  const { data: me } = useGetMeQuery();
  const query = useListAuditEntriesInfiniteQuery(action, {
    refetchOnMountOrArgChange: true,
  });
  const pages = query.isError ? undefined : query.currentData?.pages;
  const entries = pages?.flatMap((page) => page.entries);

  return {
    action,
    filter: (value: string) => setAction(isAuditAction(value) ? value : null),
    myId: me?.id,
    days: groupByDay(entries ?? []),
    isInitialLoading: query.isLoading || (!pages && query.isFetching),
    isRefetching: query.isFetching && !query.isFetchingNextPage && !!pages,
    isError: query.isError,
    error: query.error,
    isEmpty: entries?.length === 0,
    hasMore: !query.isError && query.hasNextPage,
    isLoadingMore: query.isFetchingNextPage,
    loadMore: () => void query.fetchNextPage(),
    retry: () => void query.refetch(),
  };
}

export type JournalPageBehavior = ReturnType<typeof useJournalPage>;
