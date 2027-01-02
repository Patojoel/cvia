import { useSearchParams } from "react-router-dom";

import { useGetMeQuery } from "@/modules/auth/infra/api/authApi";
import { usePaging } from "@/shared/hooks/usePaging";

import { groupByDay, readActionFilter } from "../../../models/AuditEntry";
import { useListAuditEntriesQuery } from "../../api/auditApi";

/** UC-086 : le journal, filtré par action, page par page. */
export function useJournalPage() {
  const [params, setParams] = useSearchParams();
  const action = readActionFilter(params.get("action"));
  const paging = usePaging();
  const { data: me } = useGetMeQuery();
  const query = useListAuditEntriesQuery(
    { action, page: paging.page, size: paging.size },
    { refetchOnMountOrArgChange: true },
  );
  // Une ancienne page sans ligne ne dit rien du nouveau filtre.
  const read = query.isError
    ? undefined
    : (query.currentData ?? (query.data?.total ? query.data : undefined));

  return {
    action,
    // Un autre filtre repart de la première page.
    filter: (value: string) =>
      setParams(value ? { action: value } : {}, { replace: true }),
    myId: me?.id,
    days: groupByDay(read?.entries ?? []),
    pagination: read && paging.paginationOf(read),
    isInitialLoading: !read && query.isFetching,
    isRefetching: !!read && query.isFetching,
    isError: query.isError,
    error: query.error,
    isEmpty: read?.total === 0,
    retry: () => void query.refetch(),
  };
}

export type JournalPageBehavior = ReturnType<typeof useJournalPage>;
