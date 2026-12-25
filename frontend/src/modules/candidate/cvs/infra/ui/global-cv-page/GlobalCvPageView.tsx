import { PageLoader } from "@/components/feedback/Loaders";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { CreateCvChooser } from "./components/CreateCvChooser";
import { CvOverviewView } from "./components/CvOverviewView";
import { useGlobalCvPage } from "./useGlobalCvPage";

/** Mes CV : E05 sans CV global, E08 avec (UC-031, UC-034, UC-035, UC-036). */
export function GlobalCvPageView() {
  const { formatMessage } = useI18n();
  const page = useGlobalCvPage();

  if (page.isInitialLoading) {
    return <PageLoader label={formatMessage({ id: "loading.cv" })} />;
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
