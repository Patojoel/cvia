import { PageLoader } from "@/components/feedback/Loaders";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { useGetMyGlobalCvQuery } from "../../api/cvsApi";
import { CvStudioView } from "./components/CvStudioView";

/** UC-036 : modifier son CV global avec l'aperçu en direct. */
export function CvEditPageView() {
  const { formatMessage } = useI18n();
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
    return <PageLoader label={formatMessage({ id: "loading.cv" })} />;
  }

  return (
    <CvStudioView
      key={query.data.id}
      target={{ kind: "global", cv: query.data }}
    />
  );
}
