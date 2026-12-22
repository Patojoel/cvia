import { QueryError } from "@/components/ui/query-error";
import { Skeleton } from "@/components/ui/skeleton";

import { CreateCvChooser } from "./components/CreateCvChooser";
import { CvOverviewView } from "./components/CvOverviewView";
import { useGlobalCvPage } from "./useGlobalCvPage";

/** Mes CV : E05 sans CV global, E08 avec (UC-031, UC-034, UC-035, UC-036). */
export function GlobalCvPageView() {
  const page = useGlobalCvPage();

  if (page.isInitialLoading) {
    return (
      <section className="flex flex-col gap-4">
        <Skeleton className="h-8 w-48" />
        <Skeleton className="h-32 w-full" />
        <Skeleton className="h-32 w-full" />
      </section>
    );
  }

  if (page.isError) {
    return (
      <QueryError
        error={page.error}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );
  }

  return page.globalCv ? (
    <CvOverviewView key={page.globalCv.id} globalCv={page.globalCv} />
  ) : (
    <CreateCvChooser hasDraft={page.hasDraft} />
  );
}
