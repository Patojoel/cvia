import { QueryError } from "@/components/ui/query-error";
import { Skeleton } from "@/components/ui/skeleton";

import { useGetMyGlobalCvQuery } from "../../api/cvsApi";
import { CvStudioView } from "./components/CvStudioView";

/** UC-036 : modifier son CV global avec l'aperçu en direct. */
export function CvEditPageView() {
  const query = useGetMyGlobalCvQuery();

  if (query.isError) {
    return (
      <QueryError
        error={query.error}
        onRetry={() => void query.refetch()}
        isRetrying={query.isFetching}
      />
    );
  }

  if (!query.data) {
    return (
      <section className="flex flex-col gap-3">
        <Skeleton className="h-10 w-full rounded-xl" />
        <Skeleton className="h-64 w-full rounded-xl" />
      </section>
    );
  }

  return (
    <CvStudioView
      key={query.data.id}
      target={{ kind: "global", cv: query.data }}
    />
  );
}
